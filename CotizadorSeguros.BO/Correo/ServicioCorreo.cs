using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Correo
{
    // Envio de correos (RF-07). Dos implementaciones:
    //  - Smtp: servidor, puerto, usuario y contrasena SOLO de variables de entorno
    //    (nunca del codigo ni del Web.config: el repo es publico).
    //  - Carpeta: deja cada correo como un .eml en una carpeta local; es la de
    //    Debug, para probar sin servidor de correo.
    public interface IServicioCorreo
    {
        void Enviar(MensajeCorreo mensaje);
    }

    // Falta o esta mal una variable de entorno del correo.
    public sealed class ConfiguracionCorreoException : InvalidOperationException
    {
        public ConfiguracionCorreoException(string mensaje) : base(mensaje) { }
    }

    public static class ServicioCorreo
    {
        public const string VarModo = "INSURMASTER_CORREO_MODO";            // Smtp | Carpeta
        public const string VarCarpeta = "INSURMASTER_CORREO_CARPETA";
        public const string VarRemitente = "INSURMASTER_CORREO_REMITENTE";
        public const string VarHost = "INSURMASTER_SMTP_HOST";
        public const string VarPuerto = "INSURMASTER_SMTP_PUERTO";
        public const string VarUsuario = "INSURMASTER_SMTP_USUARIO";
        public const string VarClave = "INSURMASTER_SMTP_CLAVE";
        public const string VarSsl = "INSURMASTER_SMTP_SSL";                 // true por defecto

        public const string RemitentePorDefecto = "no-responder@insurmaster.local";

        // Las pruebas lo reemplazan.
        internal static IServicioCorreo Reemplazo;

        // Modo: variable de entorno, si no la clave CorreoModo del Web.config, si no
        // Carpeta en Debug y Smtp en Release.
        public static IServicioCorreo Actual
        {
            get
            {
                if (Reemplazo != null) return Reemplazo;
                var modo = Valor(VarModo, "CorreoModo");
                if (string.IsNullOrEmpty(modo))
                {
#if DEBUG
                    modo = "Carpeta";
#else
                    modo = "Smtp";
#endif
                }
                return string.Equals(modo, "Smtp", StringComparison.OrdinalIgnoreCase)
                    ? (IServicioCorreo)new ServicioCorreoSmtp()
                    : new ServicioCorreoCarpeta(CarpetaConfigurada());
            }
        }

        // Carpeta de los .eml: variable de entorno, clave CorreoCarpeta del Web.config,
        // o App_Data\Correos del sitio.
        public static string CarpetaConfigurada()
        {
            var carpeta = Valor(VarCarpeta, "CorreoCarpeta");
            return string.IsNullOrEmpty(carpeta)
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "Correos")
                : carpeta;
        }

        // Direccion del sitio para los links de los correos (clave UrlPublica del Web.config),
        // sin la barra final; null si no esta configurada. Nunca sale del Host del pedido.
        public static string UrlPublica
        {
            get
            {
                var url = UrlPublicaReemplazo ?? ConfigurationManager.AppSettings["UrlPublica"];
                return string.IsNullOrWhiteSpace(url) ? null : url.Trim().TrimEnd('/');
            }
        }
        internal static string UrlPublicaReemplazo;   // para las pruebas

        // La direccion sin espacios, o null si no es una (sola) direccion de correo.
        internal static string DireccionValida(string email)
        {
            email = email?.Trim();
            if (string.IsNullOrEmpty(email) || email.IndexOfAny(new[] { ',', ';', '\r', '\n' }) >= 0) return null;
            try { return new MailAddress(email).Address == email ? email : null; }
            catch (FormatException) { return null; }
        }

        internal static string Remitente() => Valor(VarRemitente, null) ?? RemitentePorDefecto;

        internal static string Valor(string variable, string clave)
        {
            var v = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(v) && clave != null) v = ConfigurationManager.AppSettings[clave];
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }

        internal static MailMessage Armar(MensajeCorreo m) =>
            new MailMessage(Remitente(), m.Para, m.Asunto, m.Cuerpo)
            {
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8,
                IsBodyHtml = false
            };
    }

    public class ServicioCorreoSmtp : IServicioCorreo
    {
        public void Enviar(MensajeCorreo mensaje)
        {
            var host = ServicioCorreo.Valor(ServicioCorreo.VarHost, null)
                       ?? throw new ConfiguracionCorreoException("Falta la variable de entorno " + ServicioCorreo.VarHost + ".");
            var puerto = int.TryParse(ServicioCorreo.Valor(ServicioCorreo.VarPuerto, null), out var p) && p > 0 && p < 65536 ? p : 587;
            var ssl = !string.Equals(ServicioCorreo.Valor(ServicioCorreo.VarSsl, null), "false", StringComparison.OrdinalIgnoreCase);
            var usuario = ServicioCorreo.Valor(ServicioCorreo.VarUsuario, null);
            var clave = Environment.GetEnvironmentVariable(ServicioCorreo.VarClave);
            if (usuario != null && string.IsNullOrEmpty(clave))
                throw new ConfiguracionCorreoException("Falta la variable de entorno " + ServicioCorreo.VarClave + ".");

            using (var cliente = new SmtpClient(host, puerto) { EnableSsl = ssl, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 15000 })
            using (var correo = ServicioCorreo.Armar(mensaje))
            {
                if (usuario != null) cliente.Credentials = new NetworkCredential(usuario, clave);
                cliente.Send(correo);
            }
        }
    }

    public class ServicioCorreoCarpeta : IServicioCorreo
    {
        private readonly string _carpeta;

        public ServicioCorreoCarpeta(string carpeta) { _carpeta = carpeta; }

        public string Carpeta => _carpeta;

        // SmtpClient ya sabe escribir el .eml (SpecifiedPickupDirectory).
        public void Enviar(MensajeCorreo mensaje)
        {
            Directory.CreateDirectory(_carpeta);
            using (var cliente = new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = _carpeta })
            using (var correo = ServicioCorreo.Armar(mensaje))
                cliente.Send(correo);
        }
    }
}
