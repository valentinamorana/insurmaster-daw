using System;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class FactoresRiesgo : System.Web.UI.Page
    {
        private readonly BO_FactorRiesgo _bo = new BO_FactorRiesgo();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!IsPostBack) Cargar();
        }

        private void Cargar() { Grid.DataSource = _bo.Listar(); Grid.DataBind(); }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                int id = int.Parse(HfId.Value);
                var f = id > 0 ? _bo.ObtenerPorId(id) : new FactorRiesgo();
                f.Tipo = (TipoFactor)int.Parse(DdlTipo.SelectedValue);
                f.Clave = TxtClave.Text.Trim();
                f.Multiplicador = decimal.Parse(TxtMult.Text, CultureInfo.InvariantCulture);
                f.Descripcion = TxtDesc.Text;
                if (f.Id == 0) _bo.Alta(f); else _bo.Modificar(f);
                Mensaje("Factor guardado.", "alert-success");
                Limpiar(); Cargar();
            }
            catch (Exception ex) { Mensaje(ex.Message, "alert-danger"); }
        }

        protected void BtnCancelar_Click(object sender, EventArgs e) => Limpiar();

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var f = _bo.ObtenerPorId(id); if (f == null) return;
                HfId.Value = f.Id.ToString();
                DdlTipo.SelectedValue = ((int)f.Tipo).ToString();
                TxtClave.Text = f.Clave;
                TxtMult.Text = f.Multiplicador.ToString("0.0000", CultureInfo.InvariantCulture);
                TxtDesc.Text = f.Descripcion;
                formTitulo.InnerText = "Editar factor #" + f.Id;
            }
            else if (e.CommandName == "Eliminar") { _bo.Baja(id); Mensaje("Factor dado de baja.", "alert-success"); Cargar(); }
        }

        private void Limpiar()
        {
            HfId.Value = "0"; TxtClave.Text = TxtMult.Text = TxtDesc.Text = "";
            DdlTipo.SelectedIndex = 0;
            formTitulo.InnerText = "Nuevo factor";
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
