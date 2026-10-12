using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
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
    // la tenga, reemplaza su texto por la traduccion. El HTML estatico usa
    // <%: T("CLAVE") %> y, dentro de templates, <%# T("CLAVE") %>.
    //
    // Si una clave no tiene traduccion en ningun idioma el control no se toca:
    // queda el literal del markup.
    public abstract class PaginaTraducible : Page, IObserver<Idioma>
    {
        public const string AtributoClave = "data-i18n";
        public const string AtributoArgumento = "data-i18n-arg";
        public const string AtributoPlaceholder = "data-i18n-placeholder";
        public const string ParametroIdioma = "idioma";

        private IDisposable _suscripcion;

        protected Idioma IdiomaActual { get; private set; }

        // Clave del <title>. Se setea desde la directiva: <%@ Page ClaveTitulo="X" %>.
        public string ClaveTitulo { get; set; }

        // ---- Ciclo de vida ----

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

            VerificarAcceso();
            if (Response.IsRequestBeingRedirected) return;

            // CSRF: con esto el __VIEWSTATE de un usuario no sirve en la sesion de
            // otro. Solo con sesion iniciada: antes del login el SessionID puede
            // cambiar entre pedidos y el postback del Login fallaria.
            if (SesionSeguridad.HaySesion) ViewStateUserKey = Session.SessionID;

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
            // Pasada final: cubre filas de grillas y templates creados despues de
            // Load, y pisa los textos que el ViewState restauro del request anterior.
            AplicarTraducciones();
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
            if (_arbolListo) AplicarTraducciones();
        }

        public void OnError(Exception error)
        {
            System.Diagnostics.Trace.TraceWarning("[" + GetType().Name + ".OnError] " + error?.Message);
        }

        public void OnCompleted() { }

        // ---- Traduccion ----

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

        // Texto para el usuario de una excepcion atrapada en la pagina. Los
        // errores de negocio ya vienen traducidos desde la BO. Cualquier otra
        // (SQL, IO, null...) sale con un mensaje generico para no filtrar
        // detalles internos; el detalle queda en el trace del servidor.
        protected string MensajeError(Exception ex)
        {
            if (ex is ExcepcionNegocio || ex is ExcepcionEstadoPoliza || ex is ExcepcionEndoso || ex is ExcepcionLogin)
                return ex.Message;
            System.Diagnostics.Trace.TraceError("[" + GetType().Name + "] " + ex);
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
                case HtmlContainerControl contenedor:
                    if (TryTexto(contenedor.Attributes[AtributoClave], contenedor.Attributes[AtributoArgumento], out var textoInterno))
                        contenedor.InnerText = textoInterno;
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

                celda.Text = HttpUtility.HtmlEncode(texto);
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

        protected static void Etiquetar(HtmlControl control, string clave, object argumento = null)
        {
            control.Attributes[AtributoClave] = clave;
            if (argumento != null) control.Attributes[AtributoArgumento] = argumento.ToString();
            else control.Attributes.Remove(AtributoArgumento);
        }

        // ---- Selector de idioma ----

        protected System.Collections.Generic.List<Idioma> Idiomas => BO_Idioma.ListarActivos();
        protected int IdiomaActualId => IdiomaActual?.Id ?? 0;
        protected string CodigoIdioma => IdiomaActual?.Codigo ?? "es";
        protected string UrlConIdioma(int idiomaId) => SelectorIdioma.UrlConIdioma(Request, idiomaId);

        // ---- Ayudas de UI compartidas por las paginas ----

        // Confirmacion de baja que nombra el registro. Llamado desde <%# %> en
        // los templates de las grillas.
        // OnClientClick de confirmacion con un texto traducido.
        protected string Confirmar(string clave)
        {
            return "return confirm('" + HttpUtility.JavaScriptStringEncode(T(clave)) + "');";
        }

        protected string ConfirmarBaja(object identificador)
        {
            var nombre = (identificador ?? "").ToString().Trim();
            var texto = nombre.Length == 0 ? T("CONFIRMAR_BAJA") : T("CONFIRMAR_BAJA_DE", nombre);
            return "return confirm('" + HttpUtility.JavaScriptStringEncode(texto) + "');";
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
        public static string UrlConIdioma(HttpRequest request, int idiomaId)
        {
            var query = HttpUtility.ParseQueryString(request.Url.Query);
            query[PaginaTraducible.ParametroIdioma] = idiomaId.ToString();
            return request.Url.AbsolutePath + "?" + query;
        }
    }
}
