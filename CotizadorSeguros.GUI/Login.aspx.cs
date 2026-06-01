using System;
using CotizadorSeguros.BO;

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
            var resultado = _boUsuario.Login(TxtUsuario.Text, TxtPassword.Text);
            if (!resultado.Ok)
            {
                PanelError.Visible = true;
                LblError.Text = resultado.ErrorMessage;
                return;
            }


            // creamos la session
            Session["IdUsuario"] = resultado.Usuario.Id;
            Session["NombreUsuario"] = resultado.Usuario.NombreUsuario;
            Session["Permisos"] = resultado.Usuario.Permisos;

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
