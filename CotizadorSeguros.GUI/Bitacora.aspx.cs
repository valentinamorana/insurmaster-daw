using System;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Bitacora : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "VER_BITACORA" };

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                FijarOrden(GridEventos, "Fecha", false);
                CargarModulos();
                Cargar();
            }
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            GridEventos.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtDesde.Text = TxtHasta.Text = TxtUsuarioId.Text = "";
            DdlSeveridad.SelectedIndex = 0;
            DdlTipoEvento.SelectedIndex = 0;
            if (DdlModulo.Items.Count > 0) DdlModulo.SelectedIndex = 0;
            GridEventos.PageIndex = 0;
            Cargar();
        }

        protected void BtnPdf_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            if (!int.TryParse(TxtDias.Text, out var dias)) return;
            try
            {
                var bytes = BO_Bitacora.ExportarPdfUltimosDias(dias);
                Response.Clear();
                Response.ContentType = "application/pdf";
                Response.AddHeader("Content-Disposition",
                    $"attachment;filename=bitacora_ultimos_{dias}_dias_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
                Response.BinaryWrite(bytes);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true; PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(System.Web.HttpUtility.HtmlEncode(texto)));
        }

        protected void GridEventos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridEventos.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // ---- Orden por columna ----
        // Mismo comportamiento que el resto de las grillas (PaginaTraducible), pero el
        // orden se aplica en la base: la grilla esta paginada. Por defecto, la fecha
        // del mas nuevo al mas viejo.

        protected void GridEventos_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (!DAL_Bitacora.EsOrdenable(e.SortExpression)) return;
            AlternarOrden(GridEventos, e.SortExpression);
            Cargar();
        }

        private void Cargar()
        {
            var filtro = ConstruirFiltro();
            var res = BO_Bitacora.Listar(filtro);
            // La base devuelve solo la pagina pedida: la grilla tiene que saber el
            // total para armar el paginador (sin esto creia que habia una sola pagina
            // y los eventos a partir del 51 no se podian ver).
            GridEventos.VirtualItemCount = res.TotalRegistros;
            GridEventos.DataSource = res.Eventos;
            GridEventos.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("BITACORA_LBL_TOTAL", res.TotalRegistros, GridEventos.PageIndex + 1));
        }

        protected void CvalRango_ServerValidate(object source, ServerValidateEventArgs args)
        {
            bool okDesde = TryFecha(TxtDesde.Text, out var desde);
            bool okHasta = TryFecha(TxtHasta.Text, out var hasta);

            if ((!okDesde && !string.IsNullOrWhiteSpace(TxtDesde.Text)) ||
                (!okHasta && !string.IsNullOrWhiteSpace(TxtHasta.Text)))
            {
                args.IsValid = false;
                return;
            }

            args.IsValid = !(okDesde && okHasta) || desde <= hasta;
        }

        private FiltroBitacora ConstruirFiltro()
        {
            var f = new FiltroBitacora
            {
                Pagina = GridEventos.PageIndex + 1,
                TamanioPagina = GridEventos.PageSize,
                OrdenarPor = OrdenColumna(GridEventos) ?? "Fecha",
                Ascendente = OrdenColumna(GridEventos) != null && OrdenAscendente(GridEventos)
            };

            if (TryFecha(TxtDesde.Text, out var desde)) f.Desde = desde;
            if (TryFecha(TxtHasta.Text, out var hasta)) f.Hasta = hasta;
            if (int.TryParse(TxtUsuarioId.Text, out var uid) && uid > 0) f.UsuarioId = uid;

            if (!string.IsNullOrWhiteSpace(DdlSeveridad.SelectedValue)
                && Enum.TryParse(DdlSeveridad.SelectedValue, out SeveridadBitacora sev))
                f.Severidad = sev;

            if (!string.IsNullOrWhiteSpace(DdlTipoEvento.SelectedValue)
                && Enum.TryParse(DdlTipoEvento.SelectedValue, out TipoEventoBitacora tipo))
                f.TipoEvento = tipo;

            if (!string.IsNullOrWhiteSpace(DdlModulo.SelectedValue))
                f.Modulo = DdlModulo.SelectedValue;

            return f;
        }

        private void CargarModulos()
        {
            var modulos = BO_Bitacora.ListarModulos();
            DdlModulo.Items.Clear();
            var todos = new ListItem(T("BITACORA_LBL_TODOS"), "");
            todos.Attributes[AtributoClave] = "BITACORA_LBL_TODOS";
            DdlModulo.Items.Add(todos);
            foreach (var m in modulos.Where(x => !string.IsNullOrEmpty(x)))
                DdlModulo.Items.Add(new ListItem(TModulo(m), m));
        }

        protected string SeveridadCss(object severidad)
        {
            switch (severidad?.ToString())
            {
                case "Warning": return "badge bg-warning text-dark";
                case "Error":   return "badge bg-danger";
                case "Critical": return "badge bg-danger fw-bold";
                default: return "badge bg-secondary";
            }
        }

    }
}
