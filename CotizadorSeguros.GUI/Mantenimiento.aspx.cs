using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Pantalla de mantenimiento que se muestra cuando la integridad esta comprometida.
    // No usa Site.Master a proposito: sin menu ni navegacion. Lo unico accionable (y solo
    // para el webmaster) es restaurar un backup o recalcular el baseline. Cualquier otra
    // pagina queda bloqueada por el chokepoint de Global.asax mientras Comprometido sea true.
    public partial class Mantenimiento : PaginaTraducible
    {
        private readonly BO_Backup _boBackup = new BO_Backup();
        private readonly BO_Restore _boRestore = new BO_Restore();

        // La sesion se controla en Init, antes de cargar el ViewState: si se
        // controlaba recien en Load, un postback de una sesion ya cerrada (ej. Salir
        // despues de un cambio de clave) fallaba la validacion del ViewState y
        // terminaba en la pagina de error.
        protected override void VerificarAcceso()
        {
            if (!SesionSeguridad.HaySesion) DenegarAcceso("Login.aspx");
            // A-01: primero el cambio de contrasena (Global.asax deja pasar a
            // CambiarClave.aspx en mantenimiento solo en ese caso).
            else if (SesionSeguridad.DebeCambiarClave) DenegarAcceso("CambiarClave.aspx");
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                DenegarAcceso("Login.aspx");
                return;
            }

            // Si la integridad ya quedo sana, no hay nada que mantener: al dashboard.
            VerificadorIntegridad.Verificar();
            if (!VerificadorIntegridad.Comprometido)
            {
                Redirigir("Default.aspx");
                return;
            }

            PanelWebmaster.Visible = EsWebmaster();
            if (PanelWebmaster.Visible)
            {
                BtnRecalcular.OnClientClick = ConfirmarAccion(new Confirmacion { Titulo = T("MANTENIMIENTO_BTN_RECALCULAR"), Mensaje = T("MANTENIMIENTO_CONFIRMAR_RECALCULAR"), Boton = T("MANTENIMIENTO_BTN_RECALCULAR"), Irreversible = true });
                CargarDetalle();
                if (!IsPostBack) CargarBackups();
            }
        }

        protected void BtnRecalcular_Click(object sender, EventArgs e)
        {
            if (!EsWebmaster()) return;
            // La BO vuelve a controlar todo (webmaster verificado y que las
            // diferencias no toquen la seguridad); aca solo se informa.
            switch (VerificadorIntegridad.RecalcularTodo())
            {
                case ResultadoRecalculo.SeguridadAlterada:
                    Mensaje(T("MANTENIMIENTO_MSG_RECALCULO_SEGURIDAD"), "alert-danger");
                    CargarDetalle();
                    CargarBackups();
                    return;
                case ResultadoRecalculo.SinPermiso:
                    return;
                case ResultadoRecalculo.Error:
                    Mensaje(T("MANTENIMIENTO_MSG_RECALCULO_ERROR"), "alert-warning");
                    CargarDetalle();
                    CargarBackups();
                    return;
                case ResultadoRecalculo.Realizado:
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                        "Webmaster restablecio el baseline de DVH/DVV desde mantenimiento.",
                        SeveridadBitacora.Warning);
                    break;
            }
            VolverSiSano(T("MANTENIMIENTO_MSG_RECALCULO_PENDIENTE"));
        }

        protected void LnkCerrarSesion_Click(object sender, EventArgs e)
        {
            SesionSeguridad.Salir();
            Response.Redirect("Login.aspx", true);
        }

        protected void GridBackups_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Restaurar" || !EsWebmaster()) return;
            var path = Convert.ToString(e.CommandArgument);
            try
            {
                _boRestore.RestaurarFull(path);
                VolverSiSano(T("MANTENIMIENTO_MSG_RESTORE_PENDIENTE"));
            }
            catch (Exception ex)
            {
                Mensaje(T("MANTENIMIENTO_MSG_RESTORE_ERROR", MensajeError(ex)), "alert-danger");
                CargarBackups();
            }
        }

        // Re-verifica: si quedo sano vuelve al dashboard, si no informa y se queda.
        private void VolverSiSano(string mensajeSiSigueRoto)
        {
            VerificadorIntegridad.Verificar();
            if (!VerificadorIntegridad.Comprometido)
            {
                Redirigir("Default.aspx");
                return;
            }
            Mensaje(mensajeSiSigueRoto, "alert-warning");
            CargarDetalle();
            CargarBackups();
        }

        private void CargarDetalle()
        {
            var diferencias = VerificadorIntegridad.UltimasDiferencias;
            GridDetalle.DataSource = diferencias;
            GridDetalle.DataBind();
            LitTotal.Text = System.Web.HttpUtility.HtmlEncode(T("LBL_RESULTADOS", diferencias.Count));

            // Con diferencias en usuarios o permisos no se ofrece Recalcular (la BO lo
            // rechazaria igual): se explica por que y queda solo restaurar.
            var seguridad = VerificadorIntegridad.SeguridadComprometida;
            BtnRecalcular.Visible = !seguridad;
            PanelRecalcularBloqueado.Visible = seguridad;
        }

        protected void GridDetalle_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridDetalle.PageIndex = e.NewPageIndex;
            CargarDetalle();
        }

        protected void GridBackups_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GridBackups.PageIndex = e.NewPageIndex;
            CargarBackups();
        }

        private void CargarBackups()
        {
            try { GridBackups.DataSource = _boBackup.Listar(); GridBackups.DataBind(); }
            catch (Exception ex) { Mensaje(T("MANTENIMIENTO_MSG_LISTAR_ERROR", MensajeError(ex)), "alert-warning"); }
        }

        // No alcanza con el arbol cacheado en la sesion: con la integridad
        // comprometida ese arbol puede venir de vinculos agregados por SQL. WEBMASTER
        // se calcula contra la base, solo con filas cuyo DVH coincide. Se calcula
        // una vez por request.
        private bool? _esWebmaster;

        private bool EsWebmaster()
        {
            if (!_esWebmaster.HasValue)
            {
                var id = SesionSeguridad.IdUsuario;
                _esWebmaster = id.HasValue && SesionSeguridad.TienePatente("WEBMASTER")
                               && !SesionSeguridad.DebeCambiarClave
                               && BO_Usuario.EsWebmasterConfiable(id.Value);
            }
            return _esWebmaster.Value;
        }

        private void Redirigir(string pagina)
        {
            Response.Redirect(pagina, false);
            Context.ApplicationInstance.CompleteRequest();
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
