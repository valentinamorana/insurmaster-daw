using System;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // "Reportar un problema" (RF-06): cualquier usuario con sesion. Crea una incidencia
    // Funcional y muestra las que reporto el usuario (y ninguna otra).
    public partial class ReportarProblema : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new string[0];

        // Lo guarda Global.Application_Error: el ultimo error de la sesion (sin stack).
        public const string ClaveUltimoError = "UltimoErrorSesion";

        // Pagina desde la que se reporta: solo una ruta de la app, sin query string.
        private static readonly Regex RxPagina = new Regex(@"^~?/[A-Za-z0-9_\-/]{1,100}\.aspx$");

        private readonly BO_Incidencia _bo = new BO_Incidencia();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                var origen = Request.QueryString["pagina"];
                HfPagina.Value = origen != null && RxPagina.IsMatch(origen) ? origen : "-";
                CargarMisReportes();
            }
        }

        private void CargarMisReportes()
        {
            GridMisReportes.DataSource = _bo.MisReportes();
            GridMisReportes.DataBind();
        }

        protected void BtnEnviar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            try
            {
                var numero = _bo.Reportar(TxtQuePaso.Text, TxtEsperaba.Text,
                    RxPagina.IsMatch(HfPagina.Value ?? "") ? HfPagina.Value : "-",
                    Session[ClaveUltimoError] as string);
                Session.Remove(ClaveUltimoError);
                TxtQuePaso.Text = TxtEsperaba.Text = "";
                Mensaje(T("REPORTE_MSG_ENVIADO", numero), "alert-success");
                CargarMisReportes();
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void GridMisReportes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Ver") return;
            try
            {
                var inc = _bo.ObtenerDetalle(LeerId(e.CommandArgument?.ToString()), out var historial);
                LblDetalleTitulo.Text = HttpUtility.HtmlEncode(inc.Numero + " · " + EstadoTexto(inc.Estado));
                RptHistorial.DataSource = historial;
                RptHistorial.DataBind();
                PnlDetalle.Visible = true;
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected static string EstadoTexto(object estado) => VistaIncidencia.EstadoTexto(estado);
        protected static string EstadoCss(object estado) => VistaIncidencia.EstadoCss(estado);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
