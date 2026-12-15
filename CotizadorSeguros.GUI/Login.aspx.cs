using System;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Login : PaginaTraducible
    {
        private BO_Usuario _boUsuario = new BO_Usuario();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (SesionSeguridad.HaySesion)
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ArmarSelectorIdioma();
            ArmarVerClave();
        }

        private void ArmarSelectorIdioma() => SelectorIdioma.Llenar(DdlIdioma, PhIdioma, Request, IdiomaActualId);

        // Textos que usa el script de mostrar/ocultar contrasena (los alterna en
        // aria-label y title). El aria-label inicial lo traduce PaginaTraducible
        // por data-i18n-aria.
        private void ArmarVerClave()
        {
            var mostrar = T("LOGIN_MOSTRAR_CLAVE");
            LnkVerClave.ToolTip = mostrar;
            LnkVerClave.Attributes["data-mostrar"] = mostrar;
            LnkVerClave.Attributes["data-ocultar"] = T("LOGIN_OCULTAR_CLAVE");
        }

        protected void BtnLogin_Click(object sender, EventArgs e)
        {
            // Con un campo vacio no hay intento. Un usuario con formato invalido SI se
            // procesa: la BO lo rechaza como credenciales incorrectas y lo deja en la
            // bitacora (cortarlo aca dejaba el intento sin auditar).
            if (string.IsNullOrEmpty(TxtUsuario.Text) || string.IsNullOrEmpty(TxtContrasena.Text)) return;
            Ingresar(_boUsuario.IniciarSesion(TxtUsuario.Text, TxtContrasena.Text));
        }

        private void Ingresar(ResultadoAcceso resultado)
        {
            if (!resultado.Exito)
            {
                PanelError.Visible = true;
                LblError.Text = System.Web.HttpUtility.HtmlEncode(resultado.MensajeError);
                return;
            }

            SesionSeguridad.Iniciar(resultado.Usuario);

            // La integridad ya la verifico BO_Usuario.Login (si esta comprometida, el
            // chokepoint de Global.asax manda al webmaster a Mantenimiento.aspx).

            // Cada login, de cualquier rol, saca un snapshot de la base. Que hacer y
            // que avisar lo decide la BO (BO_Backup.BackupAlIniciarSesion); la pagina
            // solo deja el aviso para el Dashboard.
            AvisarBackup(new BO_Backup().BackupAlIniciarSesion(SesionSeguridad.TienePatente("WEBMASTER")));

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // El estilo del aviso es cosa de la pantalla: la BO solo dice que paso.
        private static void AvisarBackup(ResultadoBackupLogin resultado)
        {
            if (!resultado.HayAviso) return;
            string css;
            switch (resultado.Tipo)
            {
                case TipoAvisoBackup.Salteado: css = "alert-secondary"; break;
                case TipoAvisoBackup.Error: css = "alert-warning"; break;
                default: css = "alert-info"; break;
            }
            Default.AvisarBackup(resultado.Texto, css);
        }
    }
}
