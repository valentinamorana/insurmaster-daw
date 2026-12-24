using System;
using System.Web;
using System.Web.Configuration;

namespace CotizadorSeguros.GUI
{
    // Criterio unico para las cookies propias (IM_Auth, tema).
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
    }
}
