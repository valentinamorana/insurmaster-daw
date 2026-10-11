using System;

namespace CotizadorSeguros.GUI
{
    // Pagina 404. La sirve IIS (httpErrors en Web.config) para cualquier ruta
    // inexistente y Global.Application_Error para las .aspx que no existen.
    public partial class NoEncontrado : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Se mantiene el 404 real (buscadores, monitoreo) y se evita que IIS
            // reemplace esta respuesta por su propia pagina de error.
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
        }
    }
}
