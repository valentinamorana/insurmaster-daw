using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Seguridad;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Observer del idioma (IObserver<Idioma>): toda pagina del sistema hereda
    // de aca. Al iniciar el request se suscribe a SujetoIdioma; cuando el
    // idioma cambia recibe OnNext y vuelve a traducir sus controles.
    //
    // La "etiqueta" que une un control con su texto es el atributo
    // data-i18n="CLAVE" en el markup (el equivalente del Tag de WinForms).
    // AplicarTraducciones recorre el arbol de controles y, para cada uno que
    // la tenga, reemplaza su texto por la traduccion. Todos los textos de las
    // pantallas son controles del Toolbox (asp:Label, asp:HyperLink...) con el texto
    // en espanol en el markup: es lo que muestra la vista Diseno de Visual Studio,
    // y en ejecucion se reemplaza por el del idioma actual.
    //
    // Si una clave no tiene traduccion en ningun idioma el control no se toca:
    // queda el literal del markup.
    public abstract class PaginaTraducible : Page, IObserver<Idioma>
    {
        public const string AtributoClave = "data-i18n";
        public const string AtributoArgumento = "data-i18n-arg";
        public const string AtributoPlaceholder = "data-i18n-placeholder";
        public const string AtributoAria = "data-i18n-aria";
        public const string ParametroIdioma = "idioma";

        private IDisposable _suscripcion;

        protected Idioma IdiomaActual { get; private set; }

        // Clave del <title>. Se setea desde la directiva: <%@ Page ClaveTitulo="X" %>.
        public string ClaveTitulo { get; set; }

        // ---- Fechas ----

        // Las fechas se MUESTRAN con el formato del idioma (Formato: es dd/MM/yyyy,
        // en MM/dd/yyyy) y se CARGAN como año/mes/dia en todos los idiomas: los
        // campos data-fecha, TryFecha y Formato.TextoFecha usan FormatoFecha.
        public const string FormatoFecha = Formato.FormatoEntradaFecha;
        private static readonly string[] FormatosEntrada = { FormatoFecha, "yyyy-MM-dd" };

        // Lee una fecha cargada en un campo AAAA/MM/DD (tambien acepta AAAA-MM-DD).
        // Solo de 1900 en adelante: una fecha anterior a 1753 no entra en la base y
        // la bitacora (filtro) o un descuento terminaban en la pagina de error.
        public static bool TryFecha(string texto, out DateTime fecha) =>
            DateTime.TryParseExact((texto ?? "").Trim(), FormatosEntrada,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out fecha)
            && fecha.Year >= 1900;

        // Fecha bien escrita pero anterior a 1900: para decir el motivo del rechazo.
        public static bool FechaAnteriorA1900(string texto) =>
            DateTime.TryParseExact((texto ?? "").Trim(), FormatosEntrada,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var fecha)
            && fecha.Year < 1900;

        // ---- Ciclo de vida ----

        protected override void OnPreInit(EventArgs e)
        {
            // La de es hasta saber el idioma (OnNext pone la del idioma elegido).
            System.Threading.Thread.CurrentThread.CurrentCulture = Formato.CulturaDe("es");
            base.OnPreInit(e);
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

            VerificarAcceso();
            if (Response.IsRequestBeingRedirected) return;

            // Sin cache del navegador: despues de "Salir", el boton Atras volvia a
            // mostrar la ultima pagina (por ejemplo la lista de clientes con sus datos).
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            // CSRF: con esto el __VIEWSTATE de un usuario no sirve en la sesion de
            // otro. Con sesion iniciada, el SessionID. Antes del login el SessionID
            // puede cambiar entre pedidos: se usa un token propio (A-15).
            if (SesionSeguridad.HaySesion) ViewStateUserKey = Session.SessionID;
            else if (!ProtegerFormularioSinSesion()) return;

            var sujeto = SujetoIdioma.Actual;
            _suscripcion = sujeto.Subscribe(this);

            // El selector del navbar navega a ?idioma=N. Se resuelve aca, en Init,
            // porque el master (hijo de la pagina) ya se suscribio y todavia no
            // corrio ningun Load: las grillas se bindean directamente en el idioma
            // nuevo. CambiarIdioma notifica a todos los observers del request.
            var pedido = Request.QueryString[ParametroIdioma];
            if (int.TryParse(pedido, out var idiomaId) && sujeto.CambiarIdioma(idiomaId)) return;

            OnNext(sujeto.IdiomaActual);
        }

        // ---- Formularios sin sesion: login, doble factor y recuperacion (A-15) ----
        // El token viaja en una cookie y en un campo oculto (ver BO.Seguridad.TokenFormulario).
        // Se controla en Init, antes de leer el ViewState y de cualquier evento: un envio sin
        // token, o con uno distinto, no se procesa y la pagina se muestra de nuevo con un aviso.
        private const string ParametroAviso = "aviso";
        private const string AvisoFormulario = "formulario";
        private string _tokenFormulario;

        private bool ProtegerFormularioSinSesion()
        {
            var cookie = Request.Cookies[TokenFormulario.Cookie]?.Value;
            if (IsPostBack && !TokenFormulario.Coincide(cookie, Request.Form[TokenFormulario.Campo]))
            {
                // Conserva el resto de la direccion (el token del correo, por ejemplo).
                var parametros = HttpUtility.ParseQueryString(Request.Url.Query);
                parametros[ParametroAviso] = AvisoFormulario;
                DenegarAcceso(ResolveUrl(AppRelativeVirtualPath) + "?" + parametros);
                return false;
            }
            _tokenFormulario = TokenFormulario.EsValido(cookie) ? cookie : CookiesSeguras.NuevoTokenFormulario(Context);
            ViewStateUserKey = "form:" + _tokenFormulario;
            return true;
        }

        protected override void OnLoadComplete(EventArgs e)
        {
            base.OnLoadComplete(e);
            if (!IsPostBack && _tokenFormulario != null && Request.QueryString[ParametroAviso] == AvisoFormulario)
                AvisarFormularioRechazado(T("ERR_FORMULARIO_VENCIDO"));
        }

        // Cada pagina sin sesion lo muestra en su propio panel de mensajes.
        protected virtual void AvisarFormularioRechazado(string texto) { }

        // Punto de control de acceso: PaginaSegura redirige desde aca. Va antes
        // de la suscripcion para no traducir una pagina que no se va a mostrar.
        protected virtual void VerificarAcceso() { }

        // Corta el request en el acto. Un Redirect(url, false) + CompleteRequest
        // NO frena la pagina: igual corre Load, los eventos del postback y el
        // render, y el HTML (con datos y __VIEWSTATE) viaja en el cuerpo del 302.
        // Con endResponse = true la pagina se aborta antes de cualquier evento.
        protected void DenegarAcceso(string destino)
        {
            Response.Redirect(destino, true);
        }

        // Recorrer el arbol durante Init rompe las grillas: leer GridView.Controls
        // o HeaderRow antes de LoadViewState las crea vacias y, en un postback,
        // las filas (y sus comandos Editar/Baja) no se reconstruyen. Por eso en
        // Init el observer solo registra el idioma; el recorrido se habilita en
        // Load, cuando el ViewState ya esta cargado.
        private bool _arbolListo;

        protected override void OnLoad(EventArgs e)
        {
            _arbolListo = true;
            base.OnLoad(e);
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (Response.IsRequestBeingRedirected) return;
            if (_tokenFormulario != null) ClientScript.RegisterHiddenField(TokenFormulario.Campo, _tokenFormulario);
            // Pasada final: cubre filas de grillas y templates creados despues de
            // Load, y pisa los textos que el ViewState restauro del request anterior.
            AplicarTraducciones();
            EstilarCheckBoxes(this);
            MarcarOrden(this);
            AsociarValidadores();
        }

        // La ayuda de los campos de fecha es un control nuevo en el medio del arbol, y el
        // ViewState se guarda por POSICION: si se agrega antes de guardarlo, en el postback
        // el estado de los controles que siguen se aplica corrido un lugar (en Clientes la
        // lista de zonas volvia vacia y no se podia guardar). Por eso va despues.
        protected override void OnSaveStateComplete(EventArgs e)
        {
            base.OnSaveStateComplete(e);
            AgregarAyudaFecha();
        }

        // ---- Orden por columna (grillas con AllowSorting) ----
        // Comportamiento comun a todas las grillas: click en un titulo ordena por esa
        // columna de menor a mayor, otro click en la misma invierte el orden; la
        // columna ordenada muestra una flecha y aria-sort. El estado vive en el
        // ViewState de la pagina, por grilla, y se mantiene al paginar y filtrar.

        protected string OrdenColumna(GridView grilla) => ViewState["OrdenCol_" + grilla.ID] as string;

        protected bool OrdenAscendente(GridView grilla) => ViewState["OrdenAsc_" + grilla.ID] as bool? ?? true;

        protected void FijarOrden(GridView grilla, string columna, bool ascendente)
        {
            ViewState["OrdenCol_" + grilla.ID] = columna;
            ViewState["OrdenAsc_" + grilla.ID] = ascendente;
        }

        protected void AlternarOrden(GridView grilla, string columna)
        {
            var mismaColumna = string.Equals(OrdenColumna(grilla), columna, StringComparison.OrdinalIgnoreCase);
            FijarOrden(grilla, columna, !mismaColumna || !OrdenAscendente(grilla));
            grilla.PageIndex = 0;
        }

        // Ordena en memoria segun la columna elegida. Solo se ordena por las columnas
        // que la pagina declara en 'claves': un SortExpression que no este ahi se ignora.
        protected List<T> Ordenar<T>(GridView grilla, IEnumerable<T> datos, IDictionary<string, Func<T, object>> claves)
        {
            var columna = OrdenColumna(grilla);
            if (columna == null || !claves.TryGetValue(columna, out var clave)) return datos.ToList();
            return (OrdenAscendente(grilla)
                    ? datos.OrderBy(clave, ComparadorOrden.Instancia)
                    : datos.OrderByDescending(clave, ComparadorOrden.Instancia)).ToList();
        }

        // Textos sin distinguir mayusculas ni acentos ("Perez" junto a "Pérez");
        // numeros, fechas y enums por su valor; los vacios primero.
        private sealed class ComparadorOrden : IComparer<object>
        {
            public static readonly ComparadorOrden Instancia = new ComparadorOrden();
            private static readonly System.Globalization.CompareInfo Cultura =
                System.Globalization.CultureInfo.GetCultureInfo("es-AR").CompareInfo;

            public int Compare(object a, object b)
            {
                if (a == null || a is string sa && sa.Length == 0) return b == null || b is string sb0 && sb0.Length == 0 ? 0 : -1;
                if (b == null || b is string sb && sb.Length == 0) return 1;
                if (a is string x && b is string y)
                    return Cultura.Compare(x, y, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
                if (a is IComparable c && a.GetType() == b.GetType()) return c.CompareTo(b);
                return string.Compare(Convert.ToString(a), Convert.ToString(b), StringComparison.CurrentCultureIgnoreCase);
            }
        }

        private const string MarcaOrden = @"\s*( ▲| ▼| <span class=""orden-indicador"">↕</span>)+$";

        // Flecha en la columna ordenada. Corre despues de traducir los titulos (que
        // pisan el texto del link) y limpia la flecha que el ViewState pueda traer.
        private void MarcarOrden(Control control)
        {
            foreach (Control hijo in control.Controls)
            {
                if (hijo is GridView grilla && grilla.AllowSorting && grilla.HeaderRow != null)
                {
                    var columna = OrdenColumna(grilla);
                    var asc = OrdenAscendente(grilla);
                    for (var i = 0; i < grilla.Columns.Count && i < grilla.HeaderRow.Cells.Count; i++)
                    {
                        var celda = grilla.HeaderRow.Cells[i];
                        var link = celda.Controls.OfType<LinkButton>().FirstOrDefault();
                        if (link == null) continue;
                        link.CssClass = "link-body-emphasis text-decoration-none text-nowrap";
                        link.Text = System.Text.RegularExpressions.Regex.Replace(link.Text, MarcaOrden, "");
                        if (string.Equals(grilla.Columns[i].SortExpression, columna, StringComparison.OrdinalIgnoreCase))
                        {
                            link.Text += asc ? " ▲" : " ▼";
                            celda.Attributes["aria-sort"] = asc ? "ascending" : "descending";
                        }
                        else link.Text += " <span class=\"orden-indicador\">↕</span>";
                    }
                }
                if (hijo.HasControls()) MarcarOrden(hijo);
            }
        }

        // asp:CheckBox pone su CssClass en un <span> que envuelve al input, no en el
        // input: con CssClass="form-check-input" Bootstrap dibujaba una caja vacia y
        // el checkbox real quedaba aparte y pegado al texto. Aca las clases van donde
        // corresponden, en todas las paginas por igual. (Las CheckBoxList se estilan
        // por CSS: .lista-checks en Site.css.)
        private static void EstilarCheckBoxes(Control control)
        {
            foreach (Control hijo in control.Controls)
            {
                if (hijo is CheckBox chk && !(hijo.Parent is CheckBoxList))
                {
                    chk.InputAttributes["class"] = "form-check-input";
                    if (!string.IsNullOrEmpty(chk.Text)) chk.LabelAttributes["class"] = "form-check-label";
                }
                if (hijo.HasControls()) EstilarCheckBoxes(hijo);
            }
        }

        // Accesibilidad (RF-09): el mensaje de cada validador queda asociado a su campo
        // (aria-describedby, lo lee el lector de pantalla al llegar al campo) y un campo
        // con error queda marcado (aria-invalid). Vale para todas las paginas.
        // Campos de fecha (data-fecha): ayuda visible con el formato de carga, debajo
        // del campo y asociada con aria-describedby. El placeholder solo no alcanza:
        // desaparece en cuanto se empieza a escribir. Una sola vez por pagina, para
        // todos los campos, en vez de repetirla en cada .aspx.
        public const string SufijoAyudaFecha = "_formato";

        private void AgregarAyudaFecha()
        {
            var campos = new List<TextBox>();
            BuscarCamposFecha(this, campos);
            foreach (var campo in campos)
            {
                var id = campo.ClientID + SufijoAyudaFecha;
                var padre = campo.Parent;
                if (padre == null || padre.FindControl(campo.ID + SufijoAyudaFecha) != null) continue;
                var ayuda = new LiteralControl("<div id=\"" + id + "\" class=\"form-text ayuda-fecha\">"
                    + HttpUtility.HtmlEncode(T("LBL_AYUDA_FECHA", T("LBL_FORMATO_FECHA"))) + "</div>") { ID = campo.ID + SufijoAyudaFecha };
                try { padre.Controls.AddAt(padre.Controls.IndexOf(campo) + 1, ayuda); }
                catch (HttpException) { continue; }   // contenedor con bloques <%= %>: queda el placeholder
                var ids = (campo.Attributes["aria-describedby"] ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (Array.IndexOf(ids, id) < 0)
                    campo.Attributes["aria-describedby"] = string.Join(" ", ids.Concat(new[] { id }));
            }
        }

        private static void BuscarCamposFecha(Control raiz, List<TextBox> campos)
        {
            foreach (Control c in raiz.Controls)
            {
                if (c is TextBox t && t.Visible && t.Attributes["data-fecha"] == "true") campos.Add(t);
                if (c.HasControls()) BuscarCamposFecha(c, campos);
            }
        }

        private void AsociarValidadores()
        {
            foreach (System.Web.UI.IValidator iv in Validators)
            {
                if (!(iv is BaseValidator v) || !v.Visible || string.IsNullOrEmpty(v.ControlToValidate)) continue;
                if (!(v.NamingContainer?.FindControl(v.ControlToValidate) is WebControl campo)) continue;
                var ids = (campo.Attributes["aria-describedby"] ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (Array.IndexOf(ids, v.ClientID) < 0)
                    campo.Attributes["aria-describedby"] = string.Join(" ", ids.Concat(new[] { v.ClientID }));
                if (!v.IsValid) campo.Attributes["aria-invalid"] = "true";
            }
        }

        protected override void OnUnload(EventArgs e)
        {
            _suscripcion?.Dispose();
            base.OnUnload(e);
        }

        // ---- IObserver<Idioma> ----

        public void OnNext(Idioma value)
        {
            if (value == null) return;
            IdiomaActual = value;
            // Fechas, numeros y moneda con el formato del idioma (RF-10).
            System.Threading.Thread.CurrentThread.CurrentCulture = Formato.CulturaDe(value.Codigo);
            if (_arbolListo) AplicarTraducciones();
        }

        public void OnError(Exception error)
        {
            System.Diagnostics.Trace.TraceWarning("[" + GetType().Name + ".OnError] " + error?.Message);
        }

        public void OnCompleted() { }

        // ---- Traduccion ----

        // Para los bindeos de las paginas (Formato con el idioma actual).
        // Etiquetas de estado (D-01): la clase la decide EstadoVisual, no cada pagina.
        protected static string CssEstado(object estado) => EstadoVisual.Css(estado);
        protected static string CssActivo(object activo) => EstadoVisual.CssActivo(Convert.ToBoolean(activo));
        protected static string CssMarca(string variante) => EstadoVisual.CssMarca(variante);

        protected static string MostrarFecha(object fecha) => fecha is DateTime d ? Formato.Fecha(d) : "";
        protected static string MostrarFechaHora(object fecha) => fecha is DateTime d ? Formato.FechaHora(d) : "";
        protected static string MostrarMoneda(object valor) => valor == null || valor is DBNull ? "" : Formato.Moneda(Convert.ToDecimal(valor));
        protected static string MostrarNumero(object valor) => valor == null || valor is DBNull ? "" : Formato.Numero(Convert.ToDecimal(valor));

        protected string T(string clave) => SujetoIdioma.Actual.Traducir(clave);

        protected string T(string clave, params object[] args)
        {
            var texto = T(clave);
            try { return string.Format(texto, args); }
            catch (FormatException) { return texto; }
        }

        // Valores de enum y codigos de catalogo mostrados en grillas y combos:
        // el dato (Value) sigue siendo el codigo, solo cambia el texto visible.
        protected string TEnum(object valor) => SujetoIdioma.Actual.TraducirEnum(valor);

        protected string TComponente(CotizadorSeguros.Entity.Componente c) => SujetoIdioma.Actual.NombreComponente(c);

        // Modulo de un evento de bitacora (lo escribe el sistema).
        protected string TModulo(object modulo) => SujetoIdioma.Actual.TraducirCodigo("BITACORA_MOD_", modulo);

        // Antes/Despues de un endoso: se guarda como "Estado=Vigente;Prima=100.00".
        // Se muestra con etiquetas en el idioma actual ("State: Active · Premium: 100.00").
        // Una clave sin traduccion se muestra tal cual.
        protected string TDatosEndoso(object datos)
        {
            var texto = datos as string;
            if (string.IsNullOrWhiteSpace(texto)) return "";
            var partes = texto.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(par =>
            {
                var i = par.IndexOf('=');
                if (i <= 0) return par;
                var campo = par.Substring(0, i).Trim();
                var valor = par.Substring(i + 1).Trim();
                if (campo == "Estado") valor = SujetoIdioma.Actual.TraducirCodigo("ESTADOPOLIZA_", valor);
                return SujetoIdioma.Actual.TraducirCodigo("DATOENDOSO_", campo) + ": " + valor;
            });
            return string.Join(" · ", partes);
        }

        // Motivo de endoso guardado: si lo genero el sistema se muestra en el idioma actual.
        protected string TMotivo(object motivo) =>
            SujetoIdioma.Actual.TraducirTextoSistema(motivo as string, "ENDOSO_");

        protected string TCodigo(string prefijo, object codigo) => SujetoIdioma.Actual.TraducirCodigo(prefijo, codigo);

        // ---- Mensajes de la pagina (A-24) ----
        // Muestra el texto en el PanelMensaje de la pagina, codificado como HTML. css es la
        // clase de Bootstrap: alert-success, alert-danger...
        protected void Mensaje(string texto, string css)
        {
            var panel = MostrarPanelMensaje(css);
            panel.Controls.Clear();
            panel.Controls.Add(new LiteralControl(HttpUtility.HtmlEncode(texto)));
        }

        // Para las paginas que tienen una etiqueta fija dentro del panel: el texto queda en el
        // ViewState y se conserva en el postback siguiente.
        protected void Mensaje(string texto, string css, Label etiqueta)
        {
            MostrarPanelMensaje(css);
            etiqueta.Text = HttpUtility.HtmlEncode(texto);
        }

        // Con master, el panel esta dentro de su ContentPlaceHolder. FindControl no recorre el
        // arbol, asi que no crea las filas de las grillas antes de tiempo.
        private Panel MostrarPanelMensaje(string css)
        {
            var panel = (Master?.FindControl("MainContent") ?? this).FindControl("PanelMensaje") as Panel
                ?? throw new InvalidOperationException(GetType().Name + " no tiene un PanelMensaje.");
            panel.Visible = true;
            panel.CssClass = "alert " + css;
            return panel;
        }

        // Texto para el usuario de una excepcion atrapada en la pagina. Los
        // errores de negocio ya vienen traducidos desde la BO. Cualquier otra
        // (SQL, IO, null...) sale con un mensaje generico para no filtrar
        // detalles internos; el detalle queda en el trace del servidor.
        protected string MensajeError(Exception ex)
        {
            if (ex is ExcepcionNegocio || ex is ExcepcionEstadoPoliza || ex is ExcepcionEndoso || ex is ExcepcionLogin)
                return ex.Message;
            System.Diagnostics.Trace.TraceError("[" + GetType().Name + "] " + ex);
            if (VerificadorIntegridad.FueRechazoPorIntegridad(ex)) return T("ERR_ESCRITURA_INTEGRIDAD");
            // Texto mas largo que la columna (2628 / 8152) o numero que no entra (8115):
            // es un dato a corregir, no una falla del sistema.
            if (ex is System.Data.SqlClient.SqlException sql && (sql.Number == 2628 || sql.Number == 8152 || sql.Number == 8115))
                return T("ERROR_MSG_DATO_LARGO");
            return T("ERROR_MSG_INESPERADO");
        }

        protected virtual void AplicarTraducciones()
        {
            if (!string.IsNullOrEmpty(ClaveTitulo) && SujetoIdioma.Actual.TryTraducir(ClaveTitulo, out var titulo))
                Title = titulo;
            Traducir(this);
        }

        private void Traducir(Control control)
        {
            if (control == null) return;

            // aria-label traducible en cualquier control del Toolbox (ej. el boton de
            // cerrar de un modal, que no tiene texto visible): data-i18n-aria="CLAVE".
            if (control is WebControl conAria && TryTexto(conAria.Attributes[AtributoAria], null, out var textoAria))
                conAria.Attributes["aria-label"] = textoAria;

            switch (control)
            {
                case GridView grilla:
                    TraducirEncabezados(grilla);
                    break;
                case ListControl lista:
                    foreach (ListItem item in lista.Items)
                    {
                        if (TryTexto(item.Attributes[AtributoClave], item.Attributes[AtributoArgumento], out var texto))
                            item.Text = texto;
                    }
                    break;
                case BaseValidator validador:
                    if (TryTexto(validador, out var mensaje)) validador.ErrorMessage = HttpUtility.HtmlEncode(mensaje);
                    break;
                case Button boton:
                    if (TryTexto(boton, out var textoBoton)) boton.Text = textoBoton;
                    break;
                case LinkButton link:
                    if (TryTexto(link, out var textoLink)) link.Text = HttpUtility.HtmlEncode(textoLink);
                    break;
                case HyperLink hiper:
                    if (TryTexto(hiper, out var textoHiper)) hiper.Text = HttpUtility.HtmlEncode(textoHiper);
                    break;
                case CheckBox check:
                    if (TryTexto(check, out var textoCheck)) check.Text = HttpUtility.HtmlEncode(textoCheck);
                    break;
                case TextBox caja:
                    if (TryTexto(caja.Attributes[AtributoPlaceholder], null, out var placeholder))
                        caja.Attributes["placeholder"] = placeholder;
                    break;
                case Label etiqueta:
                    if (TryTexto(etiqueta, out var textoEtiqueta)) etiqueta.Text = HttpUtility.HtmlEncode(textoEtiqueta);
                    break;
            }

            foreach (Control hijo in control.Controls) Traducir(hijo);
        }

        // La celda del encabezado se fija al crear las filas, asi que HeaderText
        // ya no sirve en PreRender: se traduce la celda. La clave viaja en
        // AccessibleHeaderText (unico slot libre de la columna) y se limpia para
        // que no salga como abbr en el HTML.
        private void TraducirEncabezados(GridView grilla)
        {
            var encabezado = grilla.HeaderRow;
            if (encabezado == null) return;

            // Accesibilidad: el encabezado va en <thead> (los lectores de pantalla
            // lo anuncian como fila de titulos).
            grilla.UseAccessibleHeader = true;
            encabezado.TableSection = TableRowSection.TableHeader;

            for (var i = 0; i < grilla.Columns.Count && i < encabezado.Cells.Count; i++)
            {
                var celda = encabezado.Cells[i];
                var clave = grilla.Columns[i].AccessibleHeaderText;
                if (string.IsNullOrEmpty(clave))
                {
                    // Columna de botones (Editar / Baja) sin titulo visible: se le pone uno
                    // oculto para que sus celdas queden asociadas a un encabezado.
                    if (celda.Controls.Count == 0 && string.IsNullOrWhiteSpace(HttpUtility.HtmlDecode(celda.Text)))
                        celda.Text = "<span class=\"visually-hidden\">" + HttpUtility.HtmlEncode(T("COL_ACCIONES")) + "</span>";
                    continue;
                }
                if (!SujetoIdioma.Actual.TryTraducir(clave, out var texto)) continue;

                // Con AllowSorting el titulo es un link (el que ordena): se traduce el
                // link; pisar celda.Text lo borraria.
                var linkOrden = celda.Controls.OfType<LinkButton>().FirstOrDefault();
                if (linkOrden != null) linkOrden.Text = HttpUtility.HtmlEncode(texto);
                else celda.Text = HttpUtility.HtmlEncode(texto);
                if (celda is DataControlFieldHeaderCell celdaCampo) celdaCampo.AbbreviatedText = null;
            }
        }

        private static bool TryTexto(WebControl control, out string texto)
        {
            return TryTexto(control.Attributes[AtributoClave], control.Attributes[AtributoArgumento], out texto);
        }

        private static bool TryTexto(string clave, string argumento, out string texto)
        {
            texto = null;
            if (string.IsNullOrEmpty(clave)) return false;
            if (!SujetoIdioma.Actual.TryTraducir(clave, out texto)) return false;
            if (argumento != null)
            {
                try { texto = string.Format(texto, argumento); }
                catch (FormatException) { /* el texto no tiene {0}: se muestra tal cual */ }
            }
            return true;
        }

        // Para que el code-behind cambie el texto de un control sin perder la
        // traduccion: se cambia la clave (y el argumento), no el texto. Ambos
        // viven en Attributes, que va al ViewState, asi que sobreviven postbacks.
        protected static void Etiquetar(WebControl control, string clave, object argumento = null)
        {
            control.Attributes[AtributoClave] = clave;
            if (argumento != null) control.Attributes[AtributoArgumento] = argumento.ToString();
            else control.Attributes.Remove(AtributoArgumento);
        }

        // ---- Selector de idioma ----

        protected int IdiomaActualId => IdiomaActual?.Id ?? 0;
        protected string CodigoIdioma => IdiomaActual?.Codigo ?? "es";
        protected string Tema => Apariencia.Tema(Request);

        // ---- Ayudas de UI compartidas por las paginas ----

        // ---- Confirmaciones (D-04) ----
        // OnClientClick que abre el modal de Scripts/confirmacion.js con textos ya
        // traducidos. Sin Bootstrap (o sin el script) cae en confirm(), asi que la
        // accion nunca queda sin confirmar. Los textos viajan como literales JS
        // (JavaScriptStringEncode) y el script los pone con textContent.

        // Confirmacion simple con un texto traducido.
        protected string Confirmar(string clave)
        {
            return ConfirmarAccion(new Confirmacion { Mensaje = T(clave) });
        }

        // Confirmacion de baja que nombra el registro. Llamado desde <%# %> en
        // los templates de las grillas.
        protected string ConfirmarBaja(object identificador)
        {
            var nombre = (identificador ?? "").ToString().Trim();
            var texto = nombre.Length == 0 ? T("CONFIRMAR_BAJA") : T("CONFIRMAR_BAJA_DE", nombre);
            return ConfirmarAccion(new Confirmacion { Mensaje = texto, Boton = T("BTN_BAJA") });
        }

        // Accion peligrosa: muestra que se va a tocar (Detalle), que se pierde
        // (Consecuencia) y pide tildar una casilla antes de habilitar el boton.
        protected sealed class Confirmacion
        {
            public string Titulo;
            public string Mensaje;
            public string Consecuencia;
            public string Boton;
            public bool PideCasilla;
            public bool Irreversible;
            public string GrupoValidacion;
            public readonly List<KeyValuePair<string, string>> Detalle = new List<KeyValuePair<string, string>>();

            public Confirmacion Con(string etiqueta, object valor)
            {
                Detalle.Add(new KeyValuePair<string, string>(etiqueta, Convert.ToString(valor) ?? ""));
                return this;
            }
        }

        protected string ConfirmarAccion(Confirmacion c)
        {
            Func<string, string> J = s => HttpUtility.JavaScriptStringEncode(s ?? "", true);
            var detalle = string.Join(",", c.Detalle.Select(d => "[" + J(d.Key) + "," + J(d.Value) + "]"));
            var casilla = c.PideCasilla || c.Irreversible;
            var opciones = "{"
                + "t:" + J(c.Titulo ?? T("CONFIRMAR_TIT"))
                + ",m:" + J(c.Mensaje)
                + ",c:" + J(c.Consecuencia)
                + ",d:[" + detalle + "]"
                + ",i:" + (casilla ? "true" : "false")
                + ",k:" + J(casilla ? T(c.Irreversible ? "CONFIRMAR_CASILLA_IRREVERSIBLE" : "CONFIRMAR_CASILLA") : "")
                + ",b:" + J(c.Boton ?? T("BTN_CONFIRMAR"))
                + ",x:" + J(T("BTN_CANCELAR"))
                + ",g:" + J(c.GrupoValidacion)
                + "}";
            return "return window.imConfirmar ? imConfirmar(this, " + opciones + ") : confirm(" + J(c.Mensaje) + ");";
        }

        // D-04: desbloquear una cuenta o levantar el bloqueo de una IP afloja la
        // seguridad: se confirma en el modal (Usuarios y Seguridad de usuarios), nombrando la cuenta o la IP.
        protected string ConfirmarDesbloqueo(object usuario)
        {
            return ConfirmarAccion(new Confirmacion
            {
                Titulo = T("SEGUSR_BTN_DESBLOQUEAR"),
                Mensaje = T("SEGUSR_CONFIRMAR_DESBLOQUEO"),
                Boton = T("SEGUSR_BTN_DESBLOQUEAR"),
                PideCasilla = true
            }.Con(T("CONFIRMAR_LBL_USUARIO"), usuario));
        }

        // M-06: cierre de sesiones (Seguridad de usuarios y Mis sesiones).
        protected string ConfirmarCerrarSesion(object usuario)
        {
            return ConfirmarAccion(new Confirmacion
            {
                Titulo = T("SESIONES_BTN_CERRAR"),
                Mensaje = T("SESIONES_CONFIRMAR_CERRAR"),
                Boton = T("SESIONES_BTN_CERRAR"),
                PideCasilla = true
            }.Con(T("CONFIRMAR_LBL_USUARIO"), usuario));
        }

        protected string ConfirmarCerrarTodas(object usuario)
        {
            return ConfirmarAccion(new Confirmacion
            {
                Titulo = T("SESIONES_BTN_CERRAR_TODAS"),
                Mensaje = T("SESIONES_CONFIRMAR_CERRAR_TODAS"),
                Boton = T("SESIONES_BTN_CERRAR_TODAS"),
                PideCasilla = true
            }.Con(T("CONFIRMAR_LBL_USUARIO"), usuario));
        }

        protected string ConfirmarLevantarIp(object ip)
        {
            return ConfirmarAccion(new Confirmacion
            {
                Titulo = T("SEGUSR_BTN_LEVANTAR_IP"),
                Mensaje = T("SEGUSR_CONFIRMAR_LEVANTAR_IP"),
                Boton = T("SEGUSR_BTN_LEVANTAR_IP"),
                PideCasilla = true
            }.Con(T("CONFIRMAR_LBL_IP"), ip));
        }

        // Restaurar un backup (Backup y Mantenimiento): archivo, fecha y que se pierde.
        protected string ConfirmarRestaurar(object ruta, object fecha)
        {
            return ConfirmarAccion(new Confirmacion
            {
                Titulo = T("BACKUP_CONFIRMAR_TIT"),
                Mensaje = T("BACKUP_CONFIRMAR_RESTORE"),
                Consecuencia = T("BACKUP_CONFIRMAR_PERDIDA"),
                Boton = T("BACKUP_BTN_RESTAURAR"),
                Irreversible = true
            }
            .Con(T("CONFIRMAR_LBL_ARCHIVO"), System.IO.Path.GetFileName(Convert.ToString(ruta) ?? ""))
            .Con(T("CONFIRMAR_LBL_FECHA_BACKUP"), fecha is DateTime f ? Formato.FechaHora(f) : Convert.ToString(fecha)));
        }

        // Deja un modal de Bootstrap abierto despues del postback. Los validadores
        // se limpian para que un dialogo reabierto por codigo no muestre errores
        // viejos; limpiarValidacion en false SOLO cuando el dialogo se reabre
        // porque la validacion fallo.
        protected void AbrirModal(string idModal, bool limpiarValidacion = true)
        {
            var limpiar = limpiarValidacion
                ? "  if (window.Page_Validators) {" +
                  "    for (var i = 0; i < Page_Validators.length; i++) {" +
                  "      var v = Page_Validators[i];" +
                  "      if (d.contains(v)) {" +
                  "        v.isvalid = true;" +
                  "        if (typeof ValidatorUpdateDisplay === 'function') { ValidatorUpdateDisplay(v); }" +
                  "      }" +
                  "    }" +
                  "  }"
                : "";

            var script =
                "window.addEventListener('load', function () {" +
                "  var d = document.getElementById('" + idModal + "');" +
                "  if (!d) { return; }" +
                limpiar +
                "  d.addEventListener('shown.bs.modal', function () {" +
                "    var c = d.querySelector('input:not([type=hidden]):not([disabled]), textarea, select');" +
                "    if (c) { c.focus(); if (c.select) { c.select(); } }" +
                "  }, { once: true });" +
                "  bootstrap.Modal.getOrCreateInstance(d).show();" +
                "});";
            ClientScript.RegisterStartupScript(GetType(), "abrir_" + idModal, script, true);
        }
    }

    // Arma la URL a la que navega el selector de idioma: la misma pagina con el
    // mismo query string y ?idioma=N agregado o reemplazado.
    internal static class SelectorIdioma
    {
        // Arma el selector de idioma (Site.Master y Login): cada opcion lleva la URL
        // de la pagina actual con ?idioma=N y el onchange del DropDownList navega ahi,
        // sin postback. Solo se muestra si hay mas de un idioma activo para elegir.
        public static void Llenar(DropDownList lista, Control contenedor, HttpRequest request, int idiomaActualId)
        {
            var idiomas = BO_Idioma.ListarActivos();
            contenedor.Visible = idiomas.Count > 1;
            lista.Items.Clear();
            foreach (var idioma in idiomas)
                lista.Items.Add(new ListItem(idioma.Nombre, UrlConIdioma(request, idioma.Id))
                {
                    Selected = idioma.Id == idiomaActualId
                });
        }

        public static string UrlConIdioma(HttpRequest request, int idiomaId)
        {
            var query = HttpUtility.ParseQueryString(request.Url.Query);
            query[PaginaTraducible.ParametroIdioma] = idiomaId.ToString();
            return request.Url.AbsolutePath + "?" + query;
        }
    }
}
