using System;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Productos : System.Web.UI.Page
    {
        private readonly BO_Producto _bo = new BO_Producto();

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
                var p = id > 0 ? _bo.ObtenerPorId(id) : new Producto();
                p.Nombre = TxtNombre.Text.Trim();
                p.TipoSeguro = DdlTipoSeguro.SelectedValue;
                p.PrimaBase = decimal.Parse(TxtPrima.Text, CultureInfo.InvariantCulture);
                p.EdadMinima = int.Parse(TxtEdadMin.Text);
                p.EdadMaxima = int.Parse(TxtEdadMax.Text);
                p.AnioMinimoVehiculo = int.Parse(TxtAnioMin.Text);
                p.Descripcion = TxtDesc.Text;
                if (p.Id == 0) _bo.Alta(p); else _bo.Modificar(p);
                Mensaje("Producto guardado.", "alert-success");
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
                var p = _bo.ObtenerPorId(id); if (p == null) return;
                HfId.Value = p.Id.ToString();
                TxtNombre.Text = p.Nombre;
                if (DdlTipoSeguro.Items.FindByValue(p.TipoSeguro) != null) DdlTipoSeguro.SelectedValue = p.TipoSeguro;
                TxtPrima.Text = p.PrimaBase.ToString("0.00", CultureInfo.InvariantCulture);
                TxtEdadMin.Text = p.EdadMinima.ToString();
                TxtEdadMax.Text = p.EdadMaxima.ToString();
                TxtAnioMin.Text = p.AnioMinimoVehiculo.ToString();
                TxtDesc.Text = p.Descripcion;
                formTitulo.InnerText = "Editar producto #" + p.Id;
            }
            else if (e.CommandName == "Eliminar") { _bo.Baja(id); Mensaje("Producto dado de baja.", "alert-success"); Cargar(); }
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            TxtNombre.Text = TxtPrima.Text = TxtDesc.Text = "";
            TxtEdadMin.Text = "18"; TxtEdadMax.Text = "75"; TxtAnioMin.Text = "1990";
            DdlTipoSeguro.SelectedIndex = 0;
            formTitulo.InnerText = "Nuevo producto";
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
