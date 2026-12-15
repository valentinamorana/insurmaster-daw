using System;
using System.Linq;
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

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var categoria = DdlFiltroCategoria.SelectedValue;
            var lista = _bo.Listar()
                .Where(t => Contiene(texto, t.Nombre, t.Descripcion))
                .Where(t => categoria == "" || ((int)t.Tipo).ToString() == categoria)
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroCategoria.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                int id = LeerId(HfId.Value);
                var t = id > 0 ? _bo.ObtenerPorId(id) : new TipoCobertura();
                if (t == null) throw new ExcepcionNegocio(T("ERR_DATOS_PANTALLA"));
                t.Nombre = TxtNombre.Text.Trim();
                t.Tipo = (CategoriaCobertura)int.Parse(DdlCategoria.SelectedValue);
                t.PorcentajePrima = ParseDec(TxtPct.Text) ?? 0m;
                t.Franquicia = ParseDec(TxtFranq.Text);
                t.LimiteCobertura = ParseDec(TxtLimite.Text);
                t.SumaAsegurada = ParseDec(TxtSuma.Text) ?? 0m;
                t.PrimaBase = ParseDec(TxtPrima.Text) ?? 0m;
                t.Descripcion = TxtDesc.Text;
                if (t.Id == 0) _bo.Alta(t); else _bo.Modificar(t, HfVersion.Value);
                Mensaje(T("COBERTURAS_MSG_GUARDADA"), "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                ErrorEnDialogo(MensajeError(ex));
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
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var t = _bo.ObtenerPorId(id); if (t == null) return;
                HfId.Value = t.Id.ToString();
                HfVersion.Value = Concurrencia.Version(t);
                TxtNombre.Text = t.Nombre;
                DdlCategoria.SelectedValue = ((int)t.Tipo).ToString();
                TxtPct.Text = TextoDecimal(t.PorcentajePrima);
                TxtFranq.Text = TextoDecimal(t.Franquicia);
                TxtLimite.Text = TextoDecimal(t.LimiteCobertura);
                TxtSuma.Text = TextoDecimal(t.SumaAsegurada);
                TxtPrima.Text = TextoDecimal(t.PrimaBase);
                TxtDesc.Text = t.Descripcion;
                Etiquetar(tituloModal, "COBERTURAS_TIT_EDITAR", t.Id);
                Etiquetar(BtnGuardar, "BTN_GUARDAR_CAMBIOS");
                AbrirModal(Modal);
            }
            else if (e.CommandName == "Eliminar")
            {
                try { _bo.Baja(id); Mensaje(T("COBERTURAS_MSG_BAJA"), "alert-success"); Cargar(); }
                catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            }
        }

        private static decimal? ParseDec(string s)
        {
            return LeerDecimal(s);
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            HfVersion.Value = "";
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
