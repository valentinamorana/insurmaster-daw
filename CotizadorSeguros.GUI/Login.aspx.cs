using System;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Login : System.Web.UI.Page
    {
        private BO_Usuario _boUsuario = new BO_Usuario();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["IdUsuario"] != null)
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        protected void BtnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                var usuario = _boUsuario.Login(TxtUsuario.Text, TxtPassword.Text);

                Session["IdUsuario"] = usuario.Id;
                Session["NombreUsuario"] = usuario.NombreUsuario;
                Session["Permisos"] = usuario.Permisos;

                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (ExcepcionLogin ex)
            {
                PanelError.Visible = true;
                LblError.Text = ex.Message;
            }
        }
    }
}
