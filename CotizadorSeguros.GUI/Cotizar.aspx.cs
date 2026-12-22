using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Cotizar : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "COTIZAR" };

        private readonly BO_Cliente _boCliente = new BO_Cliente();
        private readonly BO_Vehiculo _boVeh = new BO_Vehiculo();
        private readonly BO_Producto _boProd = new BO_Producto();
        private readonly BO_TipoCobertura _boTC = new BO_TipoCobertura();
        private readonly BO_Descuento _boDesc = new BO_Descuento();
        private readonly BO_Cotizacion _boCot = new BO_Cotizacion();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarClientes();
                CargarProductos();
                CargarCoberturas();
                CargarDescuentos();
                MostrarCotizacionGuardada();
            }
        }

        // ---------- F5 sin cotizaciones duplicadas (Post/Redirect/Get) ----------
        // Antes el resultado se mostraba en la respuesta del POST de "Calcular": un F5
        // (o volver con Atras y reenviar) repetia el POST y creaba otra cotizacion. Ahora
        // el POST guarda el resultado en la sesion y redirige a Cotizar.aspx?cot=N; esa
        // pagina es un GET, asi que F5 solo la vuelve a mostrar. Solo se muestran las
        // cotizaciones que este usuario acaba de calcular (no se lee ?cot= de la base:
        // cambiar el numero en la URL no muestra cotizaciones ajenas).
        private const string ClaveSesionResultados = "CotizarResultados";
        private const int ResultadosGuardados = 5;

        private sealed class ResultadoCotizacion
        {
            public Cotizacion Cotizacion;
            public List<int> DescuentosElegidos;
        }

        private List<ResultadoCotizacion> ResultadosEnSesion()
        {
            if (!(Session[ClaveSesionResultados] is List<ResultadoCotizacion> lista))
                Session[ClaveSesionResultados] = lista = new List<ResultadoCotizacion>();
            return lista;
        }

        private void GuardarYRedirigir(Cotizacion c, List<int> descuentosElegidos)
        {
            var lista = ResultadosEnSesion();
            lista.RemoveAll(r => r.Cotizacion.Id == c.Id);
            lista.Add(new ResultadoCotizacion { Cotizacion = c, DescuentosElegidos = descuentosElegidos });
            // Unas pocas (varias pestanas a la vez), no todas las de la sesion.
            if (lista.Count > ResultadosGuardados) lista.RemoveRange(0, lista.Count - ResultadosGuardados);
            Response.Redirect("Cotizar.aspx?cot=" + c.Id, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // Vuelve a armar el formulario como estaba al calcular, para poder ajustar y
        // recotizar, y muestra el resultado.
        private void MostrarCotizacionGuardada()
        {
            if (!int.TryParse(Request.QueryString["cot"], out var id)) return;
            var r = ResultadosEnSesion().LastOrDefault(x => x.Cotizacion.Id == id);
            if (r == null) return;
            var c = r.Cotizacion;

            Seleccionar(DdlCliente, c.ClienteId);
            DdlCliente_SelectedIndexChanged(DdlCliente, EventArgs.Empty);
            _vehiculosMarcados = new HashSet<int>((c.Vehiculos ?? new List<CotizacionVehiculo>()).Select(v => v.VehiculoId));
            Seleccionar(DdlProducto, c.ProductoId);
            Seleccionar(DdlCobertura, c.TipoCoberturaId);
            Seleccionar(DdlVigencia, c.VigenciaMeses);
            var descuentos = new HashSet<string>(r.DescuentosElegidos.Select(d => d.ToString()));
            foreach (ListItem item in ChkDescuentos.Items) item.Selected = descuentos.Contains(item.Value);

            MostrarResultado(c);
        }

        // Si la opcion ya no esta (cliente o producto dado de baja) queda "Seleccione".
        private static void Seleccionar(ListControl lista, int valor)
        {
            if (lista.Items.FindByValue(valor.ToString()) != null) lista.SelectedValue = valor.ToString();
        }

        private void CargarClientes()
        {
            DdlCliente.Items.Clear();
            DdlCliente.Items.Add(ItemSeleccione());
            foreach (var c in _boCliente.Listar())
                DdlCliente.Items.Add(new ListItem($"{c.NombreCompleto} (DNI {c.Dni})", c.Id.ToString()));
        }

        private void CargarProductos()
        {
            DdlProducto.Items.Clear();
            DdlProducto.Items.Add(ItemSeleccione());
            foreach (var p in _boProd.Listar())
                DdlProducto.Items.Add(new ListItem($"{p.Nombre} ({T("COTIZAR_LBL_PRIMA_BASE")}: {p.PrimaBase:C0})", p.Id.ToString()));
        }

        private void CargarCoberturas()
        {
            DdlCobertura.Items.Clear();
            DdlCobertura.Items.Add(ItemSeleccione());
            foreach (var t in _boTC.Listar())
                DdlCobertura.Items.Add(new ListItem($"{t.Nombre} ({TEnum(t.Tipo)}, +{t.PorcentajePrima}%)", t.Id.ToString()));
        }

        private void CargarDescuentos()
        {
            ChkDescuentos.Items.Clear();
            // CheckBoxList no codifica el texto de los items: los datos van con HtmlEncode.
            foreach (var d in _boDesc.ListarVigentes())
                ChkDescuentos.Items.Add(new ListItem(HttpUtility.HtmlEncode($"{d.Nombre} ({DescribirDescuento(d)})"), d.Id.ToString()));
        }

        // ---------- Vehiculos del cliente (A-02) ----------
        // La lista no es un CheckBoxList: sus items viven en el ViewState y no
        // aceptarian los que arma el navegador con AJAX. Son checkboxes comunes
        // ("vehiculos", con el Id), con el mismo marcado en el servidor
        // (ListaVehiculos) y en Scripts/vehiculos-cliente.js. Se arman en cada
        // pedido (PreRender) para el cliente elegido; lo que llega del navegador
        // solo dice cuales se marcaron, y BO_Cotizacion.Cotizar vuelve a controlar
        // que cada uno sea de ese cliente.
        private const string CampoVehiculos = "vehiculos";
        private HashSet<int> _vehiculosMarcados;

        private List<int> VehiculosElegidos()
        {
            var ids = new List<int>();
            foreach (var valor in Request.Form.GetValues(CampoVehiculos) ?? new string[0])
                if (int.TryParse(valor, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) && id > 0 && !ids.Contains(id))
                    ids.Add(id);
            return ids;
        }

        protected void DdlCliente_SelectedIndexChanged(object sender, EventArgs e)
        {
            // El resultado anterior era de otro cliente: no queda a la vista. La
            // lista de vehiculos se arma en PreRender.
            PanelResultado.Visible = false;
        }

        // Sin JavaScript (noscript): mismo efecto que cambiar el cliente.
        protected void BtnVerVehiculos_Click(object sender, EventArgs e) => DdlCliente_SelectedIndexChanged(sender, e);

        protected void Page_PreRender(object sender, EventArgs e)
        {
            int.TryParse(DdlCliente.SelectedValue, out var clienteId);
            var marcados = _vehiculosMarcados ?? (IsPostBack ? new HashSet<int>(VehiculosElegidos()) : new HashSet<int>());
            var vehiculos = clienteId > 0 ? _boVeh.ListarParaCotizar(clienteId) : new List<Vehiculo>();
            LitVehiculos.Text = ListaVehiculos(vehiculos, marcados);

            var sinVehiculos = clienteId > 0 && vehiculos.Count == 0;
            if (sinVehiculos) PanelSinVehiculos.Attributes.Remove("hidden");
            else PanelSinVehiculos.Attributes["hidden"] = "hidden";
            LinkVehiculos.NavigateUrl = clienteId > 0 ? "Vehiculos.aspx?cliente=" + clienteId : "Vehiculos.aspx";

            // Datos para Scripts/vehiculos-cliente.js.
            var a = PanelVehiculosCliente.Attributes;
            a["data-vehiculos-url"] = ResolveUrl("~/VehiculosCliente.ashx");
            a["data-cliente"] = DdlCliente.ClientID;
            a["data-sin-vehiculos"] = PanelSinVehiculos.ClientID;
            a["data-link-vehiculos"] = LinkVehiculos.ClientID;
            a["data-link-base"] = ResolveUrl("~/Vehiculos.aspx") + "?cliente=";
            a["data-resultado"] = PanelResultado.ClientID;
            a["data-txt-cargando"] = T("COTIZAR_MSG_CARGANDO_VEHICULOS");
            a["data-txt-error"] = T("AJAX_ERR_GENERAL");
        }

        private static string ListaVehiculos(IEnumerable<Vehiculo> vehiculos, HashSet<int> marcados)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var v in vehiculos)
            {
                var id = v.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                sb.Append("<li><input type=\"checkbox\" name=\"").Append(CampoVehiculos)
                  .Append("\" id=\"veh_").Append(id).Append("\" value=\"").Append(id).Append('"')
                  .Append(marcados.Contains(v.Id) ? " checked=\"checked\"" : "")
                  .Append(" /><label for=\"veh_").Append(id).Append("\">")
                  .Append(HttpUtility.HtmlEncode(BO_Vehiculo.TextoParaElegir(v)))
                  .Append("</label></li>");
            }
            return sb.ToString();
        }

        protected void CvalVehiculos_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = VehiculosElegidos().Count > 0;
        }

        protected void BtnCotizar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                int clienteId = int.Parse(DdlCliente.SelectedValue);
                int productoId = int.Parse(DdlProducto.SelectedValue);
                int coberturaId = int.Parse(DdlCobertura.SelectedValue);
                int vigencia = int.Parse(DdlVigencia.SelectedValue);

                // Controles de entrada del formulario ("no eligio nada"), con el texto de
                // la pantalla. Las reglas de negocio (cliente activo y validado, tope de
                // vehiculos, vigencia, edad del producto, etc.) las aplica BO_Cotizacion.Cotizar.
                if (clienteId == 0) throw new ExcepcionNegocio(T("COTIZAR_VAL_CLIENTE"));
                if (productoId == 0) throw new ExcepcionNegocio(T("COTIZAR_VAL_PRODUCTO"));
                if (coberturaId == 0) throw new ExcepcionNegocio(T("COTIZAR_VAL_COBERTURA"));

                var vehIds = VehiculosElegidos();
                if (vehIds.Count == 0) throw new ExcepcionNegocio(T("COTIZAR_VAL_VEHICULOS"));

                var descIds = ChkDescuentos.Items.Cast<ListItem>()
                    .Where(li => li.Selected).Select(li => int.Parse(li.Value)).ToList();

                var cotizacion = _boCot.Cotizar(clienteId, vehIds, productoId, coberturaId, vigencia, descIds);

                GuardarYRedirigir(cotizacion, descIds);
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); PanelResultado.Visible = false; }
        }

        private void MostrarResultado(Cotizacion c)
        {
            PanelResultado.Visible = true;
            LitNumero.Text = HttpUtility.HtmlEncode(c.NumeroCotizacion);
            LitCliente.Text = HttpUtility.HtmlEncode(c.Cliente?.NombreCompleto ?? "-");
            LitProducto.Text = HttpUtility.HtmlEncode(c.Producto?.Nombre ?? "-");
            LitCobertura.Text = HttpUtility.HtmlEncode(c.TipoCobertura?.Nombre ?? "-");
            LitVigencia.Text = Formato.Fecha(c.VigenteHasta);

            GridVeh.DataSource = c.Vehiculos; GridVeh.DataBind();

            if (c.FactoresCliente != null)
            {
                LitFEdad.Text = c.FactoresCliente.FactorEdad.ToString("N4");
                LitFAntec.Text = c.FactoresCliente.FactorAntecedentes.ToString("N4");
                LitFHist.Text = c.FactoresCliente.FactorHistorial.ToString("N4");
                LitFTotal.Text = c.FactoresCliente.FactorTotal.ToString("N4");
            }

            GridDesc.DataSource = c.Descuentos; GridDesc.DataBind();

            LitPB.Text = Formato.Moneda(c.PrimaBase);
            LitDesc.Text = Formato.Moneda(c.MontoDescuentos);
            LitPF.Text = Formato.Moneda(c.PrimaFinal);
            // La prima es anual: lo que se paga por la vigencia elegida es su proporcion.
            LitTotalPeriodo.Text = HttpUtility.HtmlEncode(T("COTIZAR_LBL_TOTAL_PERIODO",
                c.VigenciaMeses, Formato.Moneda(BO_Poliza.PrimaDelPeriodo(c.PrimaFinal, c.VigenciaMeses))));

            LinkEmitir.NavigateUrl = "Polizas.aspx?emitir=" + c.Id;
        }

        private ListItem ItemSeleccione()
        {
            var item = new ListItem(T("COTIZAR_LBL_SELECCIONE"), "0");
            item.Attributes[AtributoClave] = "COTIZAR_LBL_SELECCIONE";
            return item;
        }

        private string DescribirDescuento(Descuento d)
        {
            switch (d.Tipo)
            {
                case TipoDescuento.Porcentaje: return $"{d.Valor}%";
                case TipoDescuento.MontoFijo: return $"${d.Valor:N0}";
                case TipoDescuento.Escalonado: return T("COTIZAR_LBL_ESCALONADO", d.Valor, d.ValorExtra ?? 0m);
                default: return TEnum(d.Tipo);
            }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
