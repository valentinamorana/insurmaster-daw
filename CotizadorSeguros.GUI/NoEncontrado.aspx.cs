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

            UrlsAbsolutas();
        }

        // IIS ejecuta esta pagina (ExecuteURL) bajo la URL que pidio el navegador,
        // que puede estar en cualquier carpeta (/a/b/inexistente): una URL relativa
        // ("Content/Site.css") se resolveria contra esa carpeta y no cargaria. El
        // markup deja "~/..." (lo usa la vista Diseno) y aca se pasan a absolutas
        // ("/Content/Site.css"), que se respetan tal cual al renderizar.
        private void UrlsAbsolutas()
        {
            LnkIcono.Href = ResolveUrl(LnkIcono.Href);
            LnkBootstrap.Href = ResolveUrl(LnkBootstrap.Href);
            LnkSite.Href = ResolveUrl(LnkSite.Href);
            ImgLogo.ImageUrl = ResolveUrl(ImgLogo.ImageUrl);
            LnkInicio.NavigateUrl = ResolveUrl(LnkInicio.NavigateUrl);
        }
    }
}
