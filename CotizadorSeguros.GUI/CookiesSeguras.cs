using System;
using System.Web;
using System.Web.Configuration;
using CotizadorSeguros.BO.Seguridad;

namespace CotizadorSeguros.GUI
{
    // Criterio unico para las cookies propias (IM_Auth, IM_Form, tema).
    //
    // A-13: el sitio publicado se usa solo por https, a traves del tunel de Cloudflare.
    // El https termina en Cloudflare y la app recibe http, asi que IsSecureConnection
    // da false. Con requireSSL (Web.Release.config) las cookies salen Secure igual,
    // tambien ASP.NET_SessionId. En desarrollo (sin requireSSL) solo bajo https.
    public static class CookiesSeguras
    {
        private static readonly Lazy<bool> RequiereSsl = new Lazy<bool>(() =>
            (WebConfigurationManager.GetSection("system.web/httpCookies") as HttpCookiesSection)?.RequireSSL == true);

        public static bool Secure(HttpRequest request) => RequiereSsl.Value || (request != null && request.IsSecureConnection);

        // A-15: crea el token de los formularios sin sesion y lo manda en su cookie, que
        // dura lo que dura abierto el navegador.
        public static string NuevoTokenFormulario(HttpContext contexto)
        {
            var token = TokenFormulario.Nuevo();
            contexto.Response.Cookies.Add(new HttpCookie(TokenFormulario.Cookie, token)
            {
                HttpOnly = true,
                Secure = CookiesSeguras.Secure(contexto.Request),
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
            return token;
        }
    }
}
