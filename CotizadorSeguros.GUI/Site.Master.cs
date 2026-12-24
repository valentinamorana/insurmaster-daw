using System;
using System.Collections.Generic;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // El master tambien es observer del idioma. El menu, el selector y el pie son
    // controles del Toolbox con data-i18n (los traduce la pagina, que recorre todo
    // el arbol incluido el master); aca se decide que opciones ve cada usuario.
    public partial class Site : System.Web.UI.MasterPage, IObserver<Idioma>
    {
        private IDisposable _suscripcion;

        protected Idioma IdiomaActual { get; private set; }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            var sujeto = SujetoIdioma.Actual;
            _suscripcion = sujeto.Subscribe(this);
            IdiomaActual = sujeto.IdiomaActual;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                Response.Redirect("Login.aspx", true);
                return;
            }
            // El texto del selector es el del modo al que se pasa.
            LnkTema.Attributes["data-i18n"] = Apariencia.EsOscuro(Request) ? "MENU_TEMA_CLARO" : "MENU_TEMA_OSCURO";
        }

        // Cierre de sesion por POST: el postback lleva el __VIEWSTATE atado a la
        // sesion (ViewStateUserKey, PaginaTraducible) y la cookie IM_Auth es
        // SameSite=Lax, asi que otro sitio no lo puede disparar. Redirect con
        // endResponse = true: la pagina no sigue (PreRender, render) sin sesion.
        protected void LnkSalir_Click(object sender, EventArgs e)
        {
            SesionSeguridad.Salir();
            Response.Redirect("Login.aspx", true);
        }

        // Modo claro u oscuro (RF-09): guarda la cookie y vuelve a la misma pagina
        // con un GET (Post/Redirect/Get), con el tema ya aplicado.
        protected void LnkTema_Click(object sender, EventArgs e)
        {
            Apariencia.Guardar(Request, Response, !Apariencia.EsOscuro(Request));
            Response.Redirect(Request.RawUrl, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected string Tema => Apariencia.Tema(Request);

        // El menu se arma en PreRender: si una accion de la pagina cambio permisos
        // o idioma, ya se ve reflejado.
        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            ArmarMenu();
            ArmarSelectorIdioma();
            LnkUsuario.Text = System.Web.HttpUtility.HtmlEncode(NombreUsuario ?? T("MENU_USUARIO"));
            Cuerpo.Attributes["data-txt-calendario"] = T("LBL_ABRIR_CALENDARIO");
            // Asistente de ayuda: URL del endpoint y textos que arma el script.
            // Reportar un problema: lleva la pagina actual (sin query string).
            LnkReportar.NavigateUrl = "~/ReportarProblema.aspx?pagina=" + System.Web.HttpUtility.UrlEncode(Request.AppRelativeCurrentExecutionFilePath);
            PnlChatbot.Attributes["data-url"] = ResolveUrl("~/Chatbot.ashx");
            PnlChatbot.Attributes["data-txt-vos"] = T("CHATBOT_LBL_VOS");
            PnlChatbot.Attributes["data-txt-asistente"] = T("CHATBOT_LBL_ASISTENTE");
            PnlChatbot.Attributes["data-txt-error"] = T("CHATBOT_ERR_GENERAL");
        }

        private void ArmarMenu()
        {
            bool P(string codigo) => UsuarioTienePatente(codigo);

            PhClientes.Visible = P(CodigoPatente.AbmCliente);
            PhCotizaciones.Visible = P(CodigoPatente.Cotizar);
            PhPolizas.Visible = P(CodigoPatente.EmitirPoliza) || P(CodigoPatente.EndosarPoliza);
            PhSiniestros.Visible = P(BO_Siniestro.PatenteDenunciar) || P(BO_Siniestro.PatenteResolver);
            PhCuotas.Visible = P(BO_Cuota.PatenteRegistrarPago);
            PhReportes.Visible = P(BO_Reportes.PatenteVerReportes) || P(BO_Incidencia.PatenteGestionar);

            PhProductos.Visible = P(CodigoPatente.AbmProducto);
            PhCoberturas.Visible = P(CodigoPatente.AbmCobertura);
            PhFactores.Visible = P(CodigoPatente.AbmFactor);
            PhDescuentos.Visible = P(CodigoPatente.AbmDescuento);
            PhCatalogos.Visible = PhProductos.Visible || PhCoberturas.Visible || PhFactores.Visible || PhDescuentos.Visible;

            PhUsuarios.Visible = P(CodigoPatente.AbmUsuario);
            PhFamilias.Visible = P(CodigoPatente.AbmFamilia);
            PhPatentes.Visible = P(CodigoPatente.AbmPatente);
            PhIdiomas.Visible = P(CodigoPatente.AbmIdioma);
            PhChatbotAdmin.Visible = P(BO_Chatbot.PatenteAbmChatbot);
            PhBitacora.Visible = P(CodigoPatente.VerBitacora);
            PhBackup.Visible = P(CodigoPatente.Webmaster);
            PhSeguridadUsuarios.Visible = P(BO_Usuario.PatenteBloquearUsuario);
            PhIncidencias.Visible = P(BO_Incidencia.PatenteGestionar);
            PhConfiguracion.Visible = P(CodigoPatente.Webmaster);
            PhSeguridad.Visible = PhUsuarios.Visible || PhFamilias.Visible || PhPatentes.Visible
                                  || PhIdiomas.Visible || PhChatbotAdmin.Visible || PhBitacora.Visible || PhBackup.Visible
                                  || PhSeguridadUsuarios.Visible || PhIncidencias.Visible || PhConfiguracion.Visible;
        }

        private void ArmarSelectorIdioma() => SelectorIdioma.Llenar(DdlIdioma, PhIdioma, Request, IdiomaActualId);

        protected override void OnUnload(EventArgs e)
        {
            _suscripcion?.Dispose();
            base.OnUnload(e);
        }

        public void OnNext(Idioma value)
        {
            if (value != null) IdiomaActual = value;
        }

        public void OnError(Exception error) { }
        public void OnCompleted() { }

        protected string T(string clave) => SujetoIdioma.Actual.Traducir(clave);

        protected int IdiomaActualId => IdiomaActual?.Id ?? 0;
        protected string CodigoIdioma => IdiomaActual?.Codigo ?? "es";

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);

        protected string NombreUsuario => SesionSeguridad.NombreUsuario;
    }
}
