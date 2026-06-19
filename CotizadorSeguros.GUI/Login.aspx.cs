using System;
using System.Collections.Generic;
using System.Configuration;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Login : System.Web.UI.Page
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

        private static bool AccesosRapidosHabilitados =>
            string.Equals(ConfigurationManager.AppSettings["AccesosRapidos"], "true",
                          StringComparison.OrdinalIgnoreCase);

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] != null)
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

            // creamos la session
            Session["IdUsuario"] = resultado.Usuario.Id;
            Session["NombreUsuario"] = resultado.Usuario.NombreUsuario;
            Session["Permisos"] = resultado.Usuario.Permisos;

            // Verificamos integridad al entrar: si esta comprometida, el chokepoint de
            // Global.asax mandara al usuario directo a Mantenimiento.aspx.
            VerificadorIntegridad.Verificar();

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
