using System;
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
            }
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

        protected void DdlCliente_SelectedIndexChanged(object sender, EventArgs e)
        {
            var clienteId = int.Parse(DdlCliente.SelectedValue);
            ChkVehiculos.Items.Clear();
            PanelSinVehiculos.Visible = false;

            if (clienteId == 0) return;

            var vehiculos = _boVeh.ListarPorCliente(clienteId);
            if (!vehiculos.Any())
            {
                PanelSinVehiculos.Visible = true;
                LinkVehiculos.NavigateUrl = "Vehiculos.aspx?cliente=" + clienteId;
            }
            else
            {
                foreach (var v in vehiculos)
                    ChkVehiculos.Items.Add(new ListItem(
                        HttpUtility.HtmlEncode($"{v.Patente} - {v.Marca} {v.Modelo} ({v.AnioFabricacion}, {TCodigo("TIPOVEHICULO_", v.TipoVehiculo)})"),
                        v.Id.ToString()));
            }
        }

        protected void CvalVehiculos_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = ChkVehiculos.Items.Cast<ListItem>().Any(i => i.Selected);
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

                var vehIds = ChkVehiculos.Items.Cast<ListItem>()
                    .Where(li => li.Selected).Select(li => int.Parse(li.Value)).ToList();
                if (vehIds.Count == 0) throw new ExcepcionNegocio(T("COTIZAR_VAL_VEHICULOS"));

                var descIds = ChkDescuentos.Items.Cast<ListItem>()
                    .Where(li => li.Selected).Select(li => int.Parse(li.Value)).ToList();

                var cotizacion = _boCot.Cotizar(clienteId, vehIds, productoId, coberturaId, vigencia, descIds);

                MostrarResultado(cotizacion);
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
            LitVigencia.Text = c.VigenteHasta.ToString("yyyy/MM/dd");

            GridVeh.DataSource = c.Vehiculos; GridVeh.DataBind();

            if (c.FactoresCliente != null)
            {
                LitFEdad.Text = c.FactoresCliente.FactorEdad.ToString("N4");
                LitFAntec.Text = c.FactoresCliente.FactorAntecedentes.ToString("N4");
                LitFHist.Text = c.FactoresCliente.FactorHistorial.ToString("N4");
                LitFTotal.Text = c.FactoresCliente.FactorTotal.ToString("N4");
            }

            GridDesc.DataSource = c.Descuentos; GridDesc.DataBind();

            LitPB.Text = c.PrimaBase.ToString("C2");
            LitDesc.Text = c.MontoDescuentos.ToString("C2");
            LitPF.Text = c.PrimaFinal.ToString("C2");
            // La prima es anual: lo que se paga por la vigencia elegida es su proporcion.
            LitTotalPeriodo.Text = HttpUtility.HtmlEncode(T("COTIZAR_LBL_TOTAL_PERIODO",
                c.VigenciaMeses, BO_Poliza.PrimaDelPeriodo(c.PrimaFinal, c.VigenciaMeses).ToString("C2")));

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
