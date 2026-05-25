using System;
using System.Diagnostics;
using System.Web;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Logging de eventos del sistema. Tolerante a fallos: errores de
    // insercion van a Trace para no cortar la operacion del caller.
    public static class BO_Bitacora
    {
        private static readonly DAL_Bitacora _dal = new DAL_Bitacora();

        public static void Log(TipoEventoBitacora tipo, string modulo, string descripcion,
                               SeveridadBitacora severidad = SeveridadBitacora.Info)
        {
            try
            {
                var ev = new EventoBitacora
                {
                    Fecha = DateTime.Now,
                    TipoEvento = tipo,
                    Modulo = modulo ?? "(sin modulo)",
                    Descripcion = Truncar(descripcion, 1000),
                    Severidad = severidad,
                    UsuarioId = Auditoria.UsuarioActual(),
                    NombreUsuario = NombreUsuarioActual(),
                    IpAddress = IpClienteActual()
                };
                _dal.Alta(ev);
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_Bitacora.Log fallo: " + ex);
            }
        }

        public static void LogAlta(string modulo, string descripcion) =>
            Log(TipoEventoBitacora.Alta, modulo, descripcion);

        public static void LogModificacion(string modulo, string descripcion) =>
            Log(TipoEventoBitacora.Modificacion, modulo, descripcion);

        public static void LogBaja(string modulo, string descripcion) =>
            Log(TipoEventoBitacora.Baja, modulo, descripcion);

        public static void LogLoginOk(string nombreUsuario, int usuarioId)
        {
            try
            {
                var ev = new EventoBitacora
                {
                    Fecha = DateTime.Now,
                    TipoEvento = TipoEventoBitacora.LoginOk,
                    Modulo = "Auth",
                    Descripcion = "Login exitoso: " + nombreUsuario,
                    Severidad = SeveridadBitacora.Info,
                    UsuarioId = usuarioId,
                    NombreUsuario = nombreUsuario,
                    IpAddress = IpClienteActual()
                };
                _dal.Alta(ev);
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_Bitacora.LogLoginOk fallo: " + ex);
            }
        }

        public static void LogLoginFail(string nombreIntento, string motivo)
        {
            try
            {
                var ev = new EventoBitacora
                {
                    Fecha = DateTime.Now,
                    TipoEvento = TipoEventoBitacora.LoginFail,
                    Modulo = "Auth",
                    Descripcion = $"Login fallido (usuario={nombreIntento}): {motivo}",
                    Severidad = SeveridadBitacora.Warning,
                    UsuarioId = null,
                    NombreUsuario = nombreIntento,
                    IpAddress = IpClienteActual()
                };
                _dal.Alta(ev);
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_Bitacora.LogLoginFail fallo: " + ex);
            }
        }

        public static void LogEndoso(string tipoEndoso, int polizaId, string detalle) =>
            Log(TipoEventoBitacora.Endoso, "Poliza",
                $"Endoso {tipoEndoso} sobre Poliza #{polizaId}: {detalle}");

        public static void LogEmision(int polizaId, string numero, decimal prima) =>
            Log(TipoEventoBitacora.Emision, "Poliza",
                $"Emision Poliza #{polizaId} {numero} - prima {prima:C2}");

        public static ResultadoBitacora Listar(FiltroBitacora filtro) => _dal.Listar(filtro);
        public static System.Collections.Generic.List<string> ListarModulos() => _dal.ListarModulosDistintos();

        // Handler es null durante Application_Start; lo usamos para detectar
        // ese contexto sin generar HttpException al acceder a Request/Session.
        private static bool EnContextoDeRequest()
        {
            var ctx = HttpContext.Current;
            return ctx != null && ctx.Handler != null;
        }

        private static string NombreUsuarioActual()
        {
            if (!EnContextoDeRequest()) return null;
            return HttpContext.Current.Session?["NombreUsuario"] as string;
        }

        private static string IpClienteActual()
        {
            if (!EnContextoDeRequest()) return null;
            var req = HttpContext.Current.Request;
            var ip = req.UserHostAddress;
            if (string.IsNullOrEmpty(ip)) ip = req.ServerVariables["REMOTE_ADDR"];
            return ip;
        }

        private static string Truncar(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
