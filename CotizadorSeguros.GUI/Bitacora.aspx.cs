using System;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Bitacora : System.Web.UI.Page
    {
        private const string PermisoVer = "VER_BITACORA";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] == null)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!TienePermiso(PermisoVer))
            {
                Mensaje("No tenes permiso para ver la bitacora.", "alert-danger");
                GridEventos.Visible = false;
                return;
            }

            if (!IsPostBack)
            {
                CargarModulos();
                Cargar();
            }
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e)
        {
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

        protected void GridEventos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridEventos.PageIndex = e.NewPageIndex;
            Cargar();
        }

        private void Cargar()
        {
            var filtro = ConstruirFiltro();
            var res = BO_Bitacora.Listar(filtro);
            GridEventos.DataSource = res.Eventos;
            GridEventos.DataBind();
            LitTotal.Text = $"{res.TotalRegistros} evento(s) - pagina {GridEventos.PageIndex + 1}";
        }

        private FiltroBitacora ConstruirFiltro()
        {
            var f = new FiltroBitacora
            {
                Pagina = GridEventos.PageIndex + 1,
                TamanioPagina = GridEventos.PageSize
            };

            if (DateTime.TryParse(TxtDesde.Text, out var desde)) f.Desde = desde;
            if (DateTime.TryParse(TxtHasta.Text, out var hasta)) f.Hasta = hasta;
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
            DdlModulo.Items.Add(new ListItem("(todos)", ""));
            foreach (var m in modulos.Where(x => !string.IsNullOrEmpty(x)))
                DdlModulo.Items.Add(new ListItem(m, m));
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

        private bool TienePermiso(string codigo)
        {
            var permisos = Session["Permisos"] as System.Collections.Generic.List<Componente>;
            return permisos != null && permisos.Any(p => p.TienePermiso(codigo));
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
