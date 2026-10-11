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

        // Credenciales semilla (ver DatosSemilla.cs). Solo se usan si AccesosRapidos esta activo.
        private static readonly Dictionary<string, string> CredencialesDemo =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["webmaster"]  = "DemoWebmaster#26",
                ["admin"]      = "DemoAdmin#26",
                ["supervisor"] = "DemoSupervisor#26",
                ["operador"]   = "DemoOperador#26",
            };

        // Solo para desarrollo: los botones entran con las contrasenas de fabrica,
        // asi que en el servidor publicado serian una puerta trasera (un clic y se
        // es webmaster). Por eso, ademas del flag, el pedido tiene que ser local.
        private bool AccesosRapidosHabilitados =>
            Request.IsLocal &&
            string.Equals(ConfigurationManager.AppSettings["AccesosRapidos"], "true",
                          StringComparison.OrdinalIgnoreCase);

        protected void Page_Load(object sender, EventArgs e)
        {
            if (SesionSeguridad.HaySesion)
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            PanelAccesosRapidos.Visible = AccesosRapidosHabilitados;
        }

        protected void BtnLogin_Click(object sender, EventArgs e)
        {
            Ingresar(_boUsuario.IniciarSesion(TxtUsuario.Text, TxtContrasena.Text));
        }

        protected void BtnAccesoRapido_Click(object sender, EventArgs e)
        {
            if (!AccesosRapidosHabilitados) return;

            var rol = ((Button)sender).CommandArgument;
            if (!CredencialesDemo.TryGetValue(rol, out var password)) return;

            Ingresar(_boUsuario.IniciarSesion(rol, password));
        }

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

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
