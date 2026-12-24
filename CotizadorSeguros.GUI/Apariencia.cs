using System;
using System.Web;

namespace CotizadorSeguros.GUI
{
    // Modo claro u oscuro (RF-09). Se guarda en una cookie del navegador (no es un
    // dato del usuario en la base): lo elige cada persona en cada equipo. El servidor
    // la lee para poner data-bs-theme en <html> al armar la pagina, asi no hay un
    // "parpadeo" claro antes de pasar a oscuro y no hace falta JavaScript.
    public static class Apariencia
    {
        public const string Cookie = "IM_Tema";
        public const string Oscuro = "dark";
        public const string Claro = "light";

        public static bool EsOscuro(HttpRequest request) =>
            string.Equals(request?.Cookies[Cookie]?.Value, Oscuro, StringComparison.Ordinal);

        // Valor para data-bs-theme. Solo "dark" o "light": el valor de la cookie
        // nunca llega tal cual al HTML.
        public static string Tema(HttpRequest request) => EsOscuro(request) ? Oscuro : Claro;

        public static void Guardar(HttpRequest request, HttpResponse response, bool oscuro)
        {
            response.Cookies.Add(new HttpCookie(Cookie, oscuro ? Oscuro : Claro)
            {
                Expires = DateTime.Now.AddYears(1),
                HttpOnly = true,
                Secure = CookiesSeguras.Secure(request),
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
        }
    }
}
