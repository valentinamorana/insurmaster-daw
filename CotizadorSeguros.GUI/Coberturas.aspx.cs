using System;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Coberturas : System.Web.UI.Page
    {
        private readonly BO_TipoCobertura _bo = new BO_TipoCobertura();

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
                var t = id > 0 ? _bo.ObtenerPorId(id) : new TipoCobertura();
                t.Nombre = TxtNombre.Text.Trim();
                t.Tipo = (CategoriaCobertura)int.Parse(DdlCategoria.SelectedValue);
                t.PorcentajePrima = ParseDec(TxtPct.Text) ?? 0m;
                t.Franquicia = ParseDec(TxtFranq.Text);
                t.LimiteCobertura = ParseDec(TxtLimite.Text);
                t.SumaAsegurada = ParseDec(TxtSuma.Text) ?? 0m;
                t.PrimaBase = ParseDec(TxtPrima.Text) ?? 0m;
                t.Descripcion = TxtDesc.Text;
                if (t.Id == 0) _bo.Alta(t); else _bo.Modificar(t);
                Mensaje("Cobertura guardada.", "alert-success");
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
                var t = _bo.ObtenerPorId(id); if (t == null) return;
                HfId.Value = t.Id.ToString();
                TxtNombre.Text = t.Nombre;
                DdlCategoria.SelectedValue = ((int)t.Tipo).ToString();
                TxtPct.Text = t.PorcentajePrima.ToString("0.00", CultureInfo.InvariantCulture);
                TxtFranq.Text = t.Franquicia?.ToString("0.00", CultureInfo.InvariantCulture);
                TxtLimite.Text = t.LimiteCobertura?.ToString("0.00", CultureInfo.InvariantCulture);
                TxtSuma.Text = t.SumaAsegurada.ToString("0.00", CultureInfo.InvariantCulture);
                TxtPrima.Text = t.PrimaBase.ToString("0.00", CultureInfo.InvariantCulture);
                TxtDesc.Text = t.Descripcion;
                formTitulo.InnerText = "Editar cobertura #" + t.Id;
            }
            else if (e.CommandName == "Eliminar") { _bo.Baja(id); Mensaje("Cobertura dada de baja.", "alert-success"); Cargar(); }
        }

        private static decimal? ParseDec(string s)
        {
            decimal v;
            if (!string.IsNullOrWhiteSpace(s) && decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v))
                return v;
            return null;
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            TxtNombre.Text = TxtPct.Text = TxtFranq.Text = TxtLimite.Text = TxtSuma.Text = TxtPrima.Text = TxtDesc.Text = "";
            DdlCategoria.SelectedIndex = 0;
            formTitulo.InnerText = "Nueva cobertura";
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
