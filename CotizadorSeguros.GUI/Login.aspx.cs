using System;
using System.Collections.Generic;
using System.Configuration;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Login : PaginaTraducible
    {
        private BO_Usuario _boUsuario = new BO_Usuario();

        // Accesos rapidos por rol (botones Webmaster/Admin/Supervisor/Operador del login):
        // eran solo para que el equipo pruebe rapido cada perfil. Quedan comentados
        // para que no esten en el login real.
        // private static readonly Dictionary<string, string> CredencialesDemo =
        //     new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        //     {
        //         ["webmaster"]  = "DemoWebmaster#26",
        //         ["admin"]      = "DemoAdmin#26",
        //         ["supervisor"] = "DemoSupervisor#26",
        //         ["operador"]   = "DemoOperador#26",
        //     };

        // private bool AccesosRapidosHabilitados =>
        //     Request.IsLocal &&
        //     string.Equals(ConfigurationManager.AppSettings["AccesosRapidos"], "true",
        //                   StringComparison.OrdinalIgnoreCase);

        protected void Page_Load(object sender, EventArgs e)
        {
            if (SesionSeguridad.HaySesion)
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // PanelAccesosRapidos.Visible = AccesosRapidosHabilitados;
        }

        protected void BtnLogin_Click(object sender, EventArgs e)
        {
            Ingresar(_boUsuario.IniciarSesion(TxtUsuario.Text, TxtContrasena.Text));
        }

        // protected void BtnAccesoRapido_Click(object sender, EventArgs e)
        // {
        //     if (!AccesosRapidosHabilitados) return;

        //     var rol = ((Button)sender).CommandArgument;
        //     if (!CredencialesDemo.TryGetValue(rol, out var password)) return;

        //     Ingresar(_boUsuario.IniciarSesion(rol, password));
        // }

        private void Ingresar(ResultadoAcceso resultado)
        {
            if (!resultado.Exito)
            {
                PanelError.Visible = true;
                LblError.Text = resultado.MensajeError;
                return;
            }

            SesionSeguridad.Iniciar(resultado.Usuario);

            // La integridad ya la verifico BO_Usuario.Login (si esta comprometida, el
            // chokepoint de Global.asax manda al webmaster a Mantenimiento.aspx).

            if (!VerificadorIntegridad.Comprometido)
                BackupAutomatico();

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // Cada login, de cualquier rol, saca un snapshot de la base (el mismo backup
        // que el boton de BackupRestore). Si falla no corta el ingreso: el resultado
        // se avisa en el Dashboard. Con la integridad comprometida no se hace, para
        // no guardar como backup una base adulterada. La ruta del archivo y el
        // detalle de un error solo los ve el webmaster (es quien administra los
        // backups); el resto ve un aviso sin datos del servidor.
        private void BackupAutomatico()
        {
            var bo = new BO_Backup();
            var esWebmaster = SesionSeguridad.TienePatente("WEBMASTER");
            try
            {
                DateTime? anterior = null;
                try { anterior = bo.UltimoBackup(); }
                catch (System.Data.SqlClient.SqlException) { /* sin historial: igual se hace el backup */ }

                var path = bo.HacerBackupAlIniciarSesion();
                if (path == null)
                {
                    // El ultimo backup es mas nuevo que el intervalo: no se repite.
                    if (esWebmaster && anterior.HasValue)
                        Default.AvisarBackup(T("BACKUP_MSG_AUTO_SALTEADO",
                            BO_Backup.HaceCuanto(anterior.Value), bo.IntervaloLoginMinutos()), "alert-secondary");
                    return;
                }
                string aviso;
                if (esWebmaster)
                    aviso = anterior.HasValue
                        ? T("BACKUP_MSG_AUTO_OK", path, BO_Backup.HaceCuanto(anterior.Value))
                        : T("BACKUP_MSG_AUTO_PRIMERO", path);
                else
                    aviso = anterior.HasValue
                        ? T("BACKUP_MSG_AUTO_OK_USUARIO", BO_Backup.HaceCuanto(anterior.Value))
                        : T("BACKUP_MSG_AUTO_PRIMERO_USUARIO");
                Default.AvisarBackup(aviso, "alert-info");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Backup automatico] " + ex.GetType().Name + ": " + ex.Message);
                Default.AvisarBackup(esWebmaster
                    ? T("BACKUP_MSG_AUTO_ERROR", MensajeError(ex))
                    : T("BACKUP_MSG_AUTO_ERROR_USUARIO"), "alert-warning");
            }
        }
    }
}
