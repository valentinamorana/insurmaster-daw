using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    // Mis sesiones (M-06): cada usuario ve donde tiene la sesion abierta y puede cerrar
    // las otras. No pide patente (alcanza con tener sesion); la BO controla que cada
    // sesion que se cierra sea del usuario que opera.
    public partial class MisSesiones : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new string[0];

        private readonly BO_SesionActiva _bo = new BO_SesionActiva();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
            BtnCerrarOtras.OnClientClick = ConfirmarAccion(new Confirmacion
            {
                Titulo = T("SESIONES_BTN_CERRAR_OTRAS"),
                Mensaje = T("SESIONES_CONFIRMAR_CERRAR_OTRAS"),
                Boton = T("SESIONES_BTN_CERRAR_OTRAS"),
                PideCasilla = true
            });
        }

        private void Cargar()
        {
            try
            {
                var lista = _bo.ListarPropias();
                GridSesiones.DataSource = lista;
                GridSesiones.DataBind();
                LitTotal.Text = HttpUtility.HtmlEncode(T("LBL_RESULTADOS", lista.Count));
                BtnCerrarOtras.Visible = lista.Any(s => !EsActual(s.Id));
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void GridSesiones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CerrarSesion") return;
            try
            {
                _bo.CerrarPropiaOtra(LeerId(e.CommandArgument?.ToString()), SesionSeguridad.IdSesionActiva ?? 0);
                Mensaje(T("SESIONES_MSG_CERRADA"), "alert-success");
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            Cargar();
        }

        protected void BtnCerrarOtras_Click(object sender, EventArgs e)
        {
            try { Mensaje(T("SESIONES_MSG_CERRADAS", _bo.CerrarPropiasOtras(SesionSeguridad.IdSesionActiva ?? 0)), "alert-success"); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
            Cargar();
        }

        protected static bool EsActual(object id) => id is int valor && valor == SesionSeguridad.IdSesionActiva;

        protected static string Navegador(object agente) => BO_SesionActiva.DescribirNavegador(agente as string);

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
