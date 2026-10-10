using System;
using System.Linq;
using System.Globalization;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Descuentos : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "ABM_DESCUENTO" };

        private const string Modal = "modalDescuento";

        private readonly BO_Descuento _bo = new BO_Descuento();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var tipo = DdlFiltroTipo.SelectedValue;
            var lista = _bo.Listar()
                .Where(d => Contiene(texto, d.Codigo, d.Nombre, d.Descripcion))
                .Where(d => tipo == "" || ((int)d.Tipo).ToString() == tipo)
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = T("LBL_RESULTADOS", lista.Count);
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroTipo.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // Busqueda de texto libre: el termino tiene que aparecer en alguno de los campos.
        private static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { AbrirModal(Modal, limpiarValidacion: false); return; }
            try
            {
                int id = int.Parse(HfId.Value);
                var d = id > 0 ? _bo.ObtenerPorId(id) : new Descuento();
                d.Codigo = TxtCodigo.Text.Trim().ToUpperInvariant();
                d.Nombre = TxtNombre.Text.Trim();
                d.Tipo = (TipoDescuento)int.Parse(DdlTipo.SelectedValue);
                d.Valor = ParseDec(TxtValor.Text) ?? 0m;
                d.ValorExtra = ParseDec(TxtValorExtra.Text);
                d.MontoMinimo = ParseDec(TxtMontoMin.Text);
                d.FechaInicioVigencia = ParseDate(TxtFIni.Text);
                d.FechaFinVigencia = ParseDate(TxtFFin.Text);
                d.RequiereAprobacion = ChkAprob.Checked;
                d.Descripcion = TxtDesc.Text;
                if (d.Id == 0) _bo.Alta(d); else _bo.Modificar(d);
                Mensaje(T("DESCUENTOS_MSG_GUARDADO"), "alert-success");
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
            if (e.CommandName == "Page") return;   // paginado: lo maneja PageIndexChanging
            int id = int.Parse(e.CommandArgument.ToString());
            if (e.CommandName == "Editar")
            {
                var d = _bo.ObtenerPorId(id); if (d == null) return;
                HfId.Value = d.Id.ToString();
                TxtCodigo.Text = d.Codigo;
                TxtNombre.Text = d.Nombre;
                DdlTipo.SelectedValue = ((int)d.Tipo).ToString();
                TxtValor.Text = d.Valor.ToString("0.00", CultureInfo.InvariantCulture);
                TxtValorExtra.Text = d.ValorExtra?.ToString("0.00", CultureInfo.InvariantCulture);
                TxtMontoMin.Text = d.MontoMinimo?.ToString("0.00", CultureInfo.InvariantCulture);
                TxtFIni.Text = d.FechaInicioVigencia?.ToString("yyyy-MM-dd");
                TxtFFin.Text = d.FechaFinVigencia?.ToString("yyyy-MM-dd");
                ChkAprob.Checked = d.RequiereAprobacion;
                TxtDesc.Text = d.Descripcion;
                Etiquetar(tituloModal, "DESCUENTOS_TIT_EDITAR", d.Id);
            }
            else if (e.CommandName == "Eliminar") { _bo.Baja(id); Mensaje(T("DESCUENTOS_MSG_BAJA"), "alert-success"); Cargar(); }
        }

        protected void CvalVigencia_ServerValidate(object source, ServerValidateEventArgs args)
        {
            bool okIni = DateTime.TryParse(TxtFIni.Text, out var ini);
            bool okFin = DateTime.TryParse(TxtFFin.Text, out var fin);

            if ((!okIni && !string.IsNullOrWhiteSpace(TxtFIni.Text)) ||
                (!okFin && !string.IsNullOrWhiteSpace(TxtFFin.Text)))
            {
                args.IsValid = false;
                return;
            }

            args.IsValid = !(okIni && okFin) || ini <= fin;
        }

        private static decimal? ParseDec(string s)
        {
            decimal v;
            if (!string.IsNullOrWhiteSpace(s) && decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v)) return v;
            return null;
        }
        private static DateTime? ParseDate(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d)) return d;
            return null;
        }

        private void Limpiar()
        {
            HfId.Value = "0";
            TxtCodigo.Text = TxtNombre.Text = TxtValor.Text = TxtValorExtra.Text = TxtMontoMin.Text = "";
            TxtFIni.Text = TxtFFin.Text = TxtDesc.Text = "";
            ChkAprob.Checked = false; DdlTipo.SelectedIndex = 0;
            Etiquetar(tituloModal, "DESCUENTOS_TIT_NUEVO");
            Etiquetar(BtnGuardar, "DESCUENTOS_BTN_CREAR");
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
