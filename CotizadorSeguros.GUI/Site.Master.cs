using System;

namespace CotizadorSeguros.GUI
{
    public partial class Site : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);

        protected string NombreUsuario => SesionSeguridad.NombreUsuario;
    }
}
