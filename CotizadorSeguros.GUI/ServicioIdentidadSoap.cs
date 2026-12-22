using System;
using System.Configuration;
using System.ServiceModel;
using CotizadorSeguros.BO.Identidad;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // IServicioIdentidad que consulta el padron por SOAP (proxy ServiceReference1).
    // Se registra en Global.asax.
    //
    // La URL sale de la configuracion, como la cadena de conexion:
    //   1. variable de entorno INSURMASTER_RENAPER_URL;
    //   2. appSettings "RenaperUrl" del Web.config;
    //   3. si no hay ninguna, el endpoint "RenaperServiceSoap" del Web.config, que
    //      apunta al servicio simulado local (RenaperService.asmx).
    public sealed class ServicioIdentidadSoap : IServicioIdentidad
    {
        public const string VariableUrl = "INSURMASTER_RENAPER_URL";
        public const string ClaveAppSettings = "RenaperUrl";
        private const string NombreEndpoint = "RenaperServiceSoap";

        private readonly string _url;

        public ServicioIdentidadSoap() : this(UrlConfigurada()) { }

        public ServicioIdentidadSoap(string url) { _url = url; }

        // null = el endpoint del Web.config.
        public static string UrlConfigurada()
        {
            var url = Environment.GetEnvironmentVariable(VariableUrl);
            if (string.IsNullOrWhiteSpace(url)) url = ConfigurationManager.AppSettings[ClaveAppSettings];
            if (string.IsNullOrWhiteSpace(url)) return null;
            url = url.Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                // Una URL mal escrita no tira abajo el arranque: se usa el servicio local.
                System.Diagnostics.Trace.TraceError($"[Identidad] {VariableUrl} / {ClaveAppSettings} no es una URL http(s) valida: se usa el endpoint del Web.config.");
                return null;
            }
            return url;
        }

        public PersonaIdentidad ConsultarPersona(string dni)
        {
            var cliente = _url == null
                ? new ServiceReference1.RenaperServiceSoapClient(NombreEndpoint)
                : new ServiceReference1.RenaperServiceSoapClient(NombreEndpoint, new EndpointAddress(_url));
            try
            {
                var p = cliente.ConsultarPersona(dni);
                cliente.Close();
                if (p == null) return null;
                return new PersonaIdentidad
                {
                    Encontrada = p.Encontrada,
                    Dni = p.Dni,
                    Nombre = p.Nombre,
                    Apellido = p.Apellido,
                    FechaNacimiento = p.FechaNacimiento,
                    Sexo = p.Sexo,
                    Nacionalidad = p.Nacionalidad,
                    Fallecido = p.Fallecido,
                    Mensaje = p.Mensaje
                };
            }
            catch
            {
                cliente.Abort();
                throw;
            }
        }
    }
}
