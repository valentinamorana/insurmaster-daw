using System;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Clientes : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_CLIENTE" };

        private const string Modal = "modalCliente";

        private readonly BO_Cliente _bo = new BO_Cliente();
        private readonly BO_FactorRiesgo _boFactor = new BO_FactorRiesgo();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarZonas();
                Cargar();
            }
        }

        protected void GridClientes_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridClientes.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void CargarZonas()
        {
            DdlCp.Items.Clear();
            DdlCp.Items.Add(new ListItem("Seleccione una zona", ""));
            foreach (var z in _boFactor.ListarPorTipo(TipoFactor.Zona).OrderBy(x => x.Clave))
            {
                var label = $"{z.Clave} (x{z.Multiplicador:0.00})";
                DdlCp.Items.Add(new ListItem(label, z.Clave));
            }
        }

        private void Cargar()
        {
            GridClientes.DataSource = _bo.Listar();
            GridClientes.DataBind();
        }

        protected void CvalFechaNac_ServerValidate(object source, ServerValidateEventArgs args)
        {
            if (!DateTime.TryParse(args.Value, out var fecha))
            {
                args.IsValid = false;
                return;
            }

            var hoy = DateTime.Today;
            int edad = hoy.Year - fecha.Year;
            if (fecha.Date > hoy.AddYears(-edad)) edad--;

            args.IsValid = edad >= 18 && edad <= 120;
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                var c = int.Parse(HfId.Value) > 0
                    ? _bo.ObtenerPorId(int.Parse(HfId.Value))
                    : new Cliente();

                c.Dni = TxtDni.Text.Trim();
                c.Nombre = TxtNombre.Text.Trim();
                c.Apellido = TxtApellido.Text.Trim();
                if (DateTime.TryParse(TxtFechaNac.Text, out var f)) c.FechaNacimiento = f;
                c.Email = string.IsNullOrWhiteSpace(TxtEmail.Text) ? null : TxtEmail.Text.Trim();
                c.Telefono = string.IsNullOrWhiteSpace(TxtTelefono.Text) ? null : TxtTelefono.Text.Trim();
                c.Direccion = string.IsNullOrWhiteSpace(TxtDireccion.Text) ? null : TxtDireccion.Text.Trim();
                c.CodigoPostal = string.IsNullOrWhiteSpace(DdlCp.SelectedValue) ? null : DdlCp.SelectedValue;
                int siniestros; int.TryParse(TxtSiniestros.Text, out siniestros);
                c.CantidadSiniestros = Math.Max(0, siniestros);
                c.AntecedentesNegativos = ChkAntecedentes.Checked;
                c.RequiereAprobacionEspecial = ChkAprobacionEspecial.Checked;
                c.Validado = true;

                if (c.Id == 0) _bo.Alta(c);
                else _bo.Modificar(c);

                Mensaje("Cliente guardado.", "alert-success");
                LimpiarForm();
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
            LimpiarForm();
            AbrirModal(Modal);
        }

        protected void GridClientes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "EditarCliente")
            {
                var c = _bo.ObtenerPorId(id);
                if (c == null) return;
                HfId.Value = c.Id.ToString();
                TxtDni.Text = c.Dni;
                TxtNombre.Text = c.Nombre;
                TxtApellido.Text = c.Apellido;
                TxtFechaNac.Text = c.FechaNacimiento.ToString("yyyy-MM-dd");
                TxtEmail.Text = c.Email;
                TxtTelefono.Text = c.Telefono;
                TxtDireccion.Text = c.Direccion;
                var match = DdlCp.Items.FindByValue(c.CodigoPostal ?? "");
                DdlCp.SelectedValue = match != null ? match.Value : "";
                TxtSiniestros.Text = c.CantidadSiniestros.ToString();
                ChkAntecedentes.Checked = c.AntecedentesNegativos;
                ChkAprobacionEspecial.Checked = c.RequiereAprobacionEspecial;
                tituloModal.InnerText = "Editar cliente #" + c.Id;
            }
            else if (e.CommandName == "EliminarCliente")
            {
                try { _bo.Baja(id); Mensaje("Cliente dado de baja.", "alert-success"); Cargar(); }
                catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
            }
        }

        private void LimpiarForm()
        {
            HfId.Value = "0";
            TxtDni.Text = TxtNombre.Text = TxtApellido.Text = TxtFechaNac.Text = "";
            TxtEmail.Text = TxtTelefono.Text = TxtDireccion.Text = "";
            if (DdlCp.Items.Count > 0) DdlCp.SelectedIndex = 0;
            TxtSiniestros.Text = "0";
            ChkAntecedentes.Checked = ChkAprobacionEspecial.Checked = false;
            tituloModal.InnerText = "Nuevo cliente";
            BtnGuardar.Text = "Crear cliente";
            PanelErrorModal.Visible = false;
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
