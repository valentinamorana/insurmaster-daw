using System;
using System.Security.Cryptography;

namespace CotizadorSeguros.BO.Seguridad
{
    // Auditoria A-15: token de los formularios que se usan sin sesion (login, doble
    // factor, recuperar y restablecer la contrasena). Con sesion, ViewStateUserKey es el
    // SessionID; sin sesion el SessionID puede cambiar entre pedidos, asi que no sirve.
    //
    // El mismo valor viaja por dos lados: una cookie propia y un campo oculto del
    // formulario. Otro sitio puede hacer que el navegador mande el formulario, pero no
    // puede leer la cookie para copiarla en el campo.
    public static class TokenFormulario
    {
        public const string Cookie = "IM_Form";
        public const string Campo = "__IM_FORM";

        private const int Largo = 43;   // 32 bytes en base64url, sin el relleno

        public static string Nuevo()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public static bool EsValido(string token)
        {
            if (token == null || token.Length != Largo) return false;
            foreach (var c in token)
                if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false;
            return true;
        }

        // El envio se acepta solo si llegan los dos y son iguales.
        public static bool Coincide(string cookie, string campo) =>
            EsValido(cookie) && Hashing.IgualesEnTiempoConstante(cookie, campo);
    }
}
