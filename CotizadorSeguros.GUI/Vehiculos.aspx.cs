using System;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Vehiculos : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_VEHICULO" };

        private const string Modal = "modalVehiculo";

        private readonly BO_Vehiculo _boVeh = new BO_Vehiculo();
        private readonly BO_Cliente _boCli = new BO_Cliente();

        protected void Page_Load(object sender, EventArgs e)
        {
            RvAnio.MaximumValue = (DateTime.Now.Year + 1).ToString();

            if (!IsPostBack)
            {
                int clienteId;
                if (!int.TryParse(Request.QueryString["cliente"], out clienteId))
                {
                    Response.Redirect("Clientes.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                HfClienteId.Value = clienteId.ToString();
                var c = _boCli.ObtenerPorId(clienteId);
                if (c == null)
                {
                    Response.Redirect("Clientes.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                LblCliente.Text = c.NombreCompleto + " (DNI " + c.Dni + ")";
                Cargar();
            }
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void Cargar()
        {
            int clienteId = int.Parse(HfClienteId.Value);
            Grid.DataSource = _boVeh.ListarPorCliente(clienteId);
            Grid.DataBind();
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                int clienteId = int.Parse(HfClienteId.Value);
                int id = int.Parse(HfVehId.Value);
                var v = id > 0 ? _boVeh.ObtenerPorId(id) : new Vehiculo { ClienteId = clienteId };
                v.Patente = TxtPatente.Text.Trim().ToUpperInvariant();
                v.Marca = TxtMarca.Text.Trim();
                v.Modelo = TxtModelo.Text.Trim();
                int anio; int.TryParse(TxtAnio.Text, out anio);
                v.AnioFabricacion = anio;
                v.NumeroMotor = string.IsNullOrWhiteSpace(TxtMotor.Text) ? null : TxtMotor.Text.Trim();
                v.NumeroChasis = string.IsNullOrWhiteSpace(TxtChasis.Text) ? null : TxtChasis.Text.Trim();
                v.TipoVehiculo = DdlTipo.SelectedValue;

                v.ValorMercado = ParseDec(TxtValorMercado.Text);
                v.ValorAsegurado = v.ValorMercado;

                if (v.Id == 0) _boVeh.Alta(v);
                else _boVeh.Modificar(v);

                Mensaje(T("VEHICULOS_MSG_GUARDADO"), "alert-success");
                Limpiar();
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(ex.Message);
                AbrirModal(Modal);
            }
        }

        protected void BtnNuevo_Click(object sender, EventArgs e)
        {
            Limpiar();
            AbrirModal(Modal);
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var v = _boVeh.ObtenerPorId(id); if (v == null) return;
                HfVehId.Value = v.Id.ToString();
                TxtPatente.Text = v.Patente;
                TxtMarca.Text = v.Marca;
                TxtModelo.Text = v.Modelo;
                TxtAnio.Text = v.AnioFabricacion.ToString();
                if (DdlTipo.Items.FindByValue(v.TipoVehiculo) != null) DdlTipo.SelectedValue = v.TipoVehiculo;
                TxtMotor.Text = v.NumeroMotor;
                TxtChasis.Text = v.NumeroChasis;
                TxtValorMercado.Text = v.ValorMercado?.ToString("0.00", CultureInfo.InvariantCulture);
                Etiquetar(tituloModal, "VEHICULOS_TIT_EDITAR", v.Id);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
            }
            else if (e.CommandName == "Eliminar")
            {
                _boVeh.Baja(id); Mensaje(T("VEHICULOS_MSG_BAJA"), "alert-success"); Cargar();
            }
        }

        private void Limpiar()
        {
            HfVehId.Value = "0";
            TxtPatente.Text = TxtMarca.Text = TxtModelo.Text = TxtAnio.Text = "";
            TxtMotor.Text = TxtChasis.Text = TxtValorMercado.Text = "";
            DdlTipo.SelectedValue = "SEDAN";
            Etiquetar(tituloModal, "VEHICULOS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "VEHICULOS_BTN_CREAR");
            PanelErrorModal.Visible = false;
        }

        private static decimal? ParseDec(string s)
        {
            decimal v;
            if (!string.IsNullOrWhiteSpace(s) &&
                decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v))
                return v;
            return null;
        }

        private void ErrorEnDialogo(string texto)
        {
            PanelErrorModal.Visible = true;
            PanelErrorModal.Controls.Clear();
            PanelErrorModal.Controls.Add(new System.Web.UI.LiteralControl(
                System.Web.HttpUtility.HtmlEncode(texto)));
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
