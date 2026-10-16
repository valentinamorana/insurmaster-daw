using System;

namespace CotizadorSeguros.GUI
{
    // Antes esta pagina cerraba la sesion con un simple GET: cualquier sitio podia
    // desloguear al usuario con un <img src=".../Logout.aspx"> (CSRF). Ahora el
    // cierre de sesion es un postback ("Salir" del menu en Site.Master y "Cerrar
    // sesion" de Mantenimiento), protegido por ViewStateUserKey y la cookie
    // SameSite. Esta URL queda solo por compatibilidad (marcadores, enlaces
    // viejos): no cierra nada, manda al Dashboard o al Login.
    public partial class Logout : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Redirect(SesionSeguridad.HaySesion ? "Default.aspx" : "Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
