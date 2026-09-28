using System;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Coberturas : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_COBERTURA" };

        private const string Modal = "modalCobertura";

        private readonly BO_TipoCobertura _bo = new BO_TipoCobertura();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar() { Grid.DataSource = _bo.Listar(); Grid.DataBind(); }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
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
                Mensaje(T("COBERTURAS_MSG_GUARDADA"), "alert-success");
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
                Etiquetar(tituloModal, "COBERTURAS_TIT_EDITAR", t.Id);
            }
            else if (e.CommandName == "Eliminar") { _bo.Baja(id); Mensaje(T("COBERTURAS_MSG_BAJA"), "alert-success"); Cargar(); }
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
            Etiquetar(tituloModal, "COBERTURAS_TIT_NUEVA");
            Etiquetar(BtnGuardar, "COBERTURAS_BTN_CREAR");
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
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }
    }
}
