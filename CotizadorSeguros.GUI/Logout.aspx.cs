using System;
using CotizadorSeguros.BO;

namespace CotizadorSeguros.GUI
{
    public partial class Logout : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            var boUsuario = new BO_Usuario();
            boUsuario.CerrarSesion();
            Session.Clear();
            Session.Abandon();
            Response.Redirect("Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
