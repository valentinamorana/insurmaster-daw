using System;

namespace CotizadorSeguros.GUI
{
    public partial class ErrorPage : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
        }

        // Global.asax deja en sesion la CLAVE del mensaje (no el texto ya
        // traducido), asi el mensaje sale en el idioma vigente al renderizar.
        protected string TextoError
        {
            get
            {
                var clave = Session?["ErrorMessage"] as string;
                return T(string.IsNullOrEmpty(clave) ? "ERROR_MSG_DEFAULT" : clave);
            }
        }
    }
}
