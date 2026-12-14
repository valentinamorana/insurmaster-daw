using System;
using System.Web;

namespace CotizadorSeguros.GUI
{
    public partial class ErrorPage : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            LblTextoError.Text = HttpUtility.HtmlEncode(TextoError);
        }

        // Global.asax deja en sesion la CLAVE del mensaje (no el texto ya
        // traducido), asi el mensaje sale en el idioma vigente al renderizar.
        protected string TextoError
        {
            get
            {
                // Solo valores conocidos: el texto nunca sale de la URL.
                if (Request.QueryString["e"] == "archivo") return T("ERROR_MSG_ARCHIVO_GRANDE");
                if (Request.QueryString["e"] == "caracteres") return T("ERROR_MSG_CARACTERES");
                var clave = Session?["ErrorMessage"] as string;
                return T(string.IsNullOrEmpty(clave) ? "ERROR_MSG_DEFAULT" : clave);
            }
        }
    }
}
