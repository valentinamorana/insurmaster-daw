using System;
using System.Diagnostics;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Logging de eventos del sistema. Tolerante a fallos: errores de
    // insercion van a Trace para no cortar la operacion del caller.
    public static class BO_Bitacora
    {
        private static readonly DAL_Bitacora _dal = new DAL_Bitacora();

        public static int? Log(TipoEventoBitacora tipo, string modulo, string descripcion,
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
                return _dal.Alta(ev);
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_Bitacora.Log fallo: " + ex);
            }
            return null;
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

        private static string Imprimible(string texto) =>
            texto == null ? null : new string(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(texto, c => char.IsControl(c) ? '?' : c)));

        public static void LogLoginFail(string nombreIntento, string motivo)
        {
            try
            {
                var ev = new EventoBitacora
                {
                    Fecha = DateTime.Now,
                    TipoEvento = TipoEventoBitacora.LoginFail,
                    Modulo = "Auth",
                    Descripcion = Truncar($"Login fallido (usuario={Imprimible(nombreIntento)}): {motivo}", 1000),
                    Severidad = SeveridadBitacora.Warning,
                    UsuarioId = null,
                    // La columna es de 50: un nombre mas largo hacia fallar el registro
                    // y el intento quedaba sin auditar.
                    NombreUsuario = Truncar(Imprimible(nombreIntento), 50),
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
                $"Endoso {tipoEndoso} sobre Póliza #{polizaId}: {detalle}");

        public static void LogEmision(int polizaId, string numero, decimal prima) =>
            Log(TipoEventoBitacora.Emision, "Poliza",
                $"Emisión Póliza #{polizaId} {numero} - prima {prima:C2}");

        // Auditoria A-04: leer la bitacora exige VER_BITACORA, como la pagina.
        public const string PatenteVer = CodigoPatente.VerBitacora;

        public static ResultadoBitacora Listar(FiltroBitacora filtro)
        {
            BO_Usuario.ExigirPatente(PatenteVer);
            return _dal.Listar(filtro);
        }

        // Para los indicadores de seguridad del tablero, que exigen su propia patente
        // (DetectorActividadSospechosa.Indicadores) y solo cuentan eventos.
        internal static ResultadoBitacora ListarSinControlDePermiso(FiltroBitacora filtro) => _dal.Listar(filtro);

        public const int MaxDiasExportacion = 365;
        public const int MaxEventosExportacion = 5000;

        // PDF con los eventos de los ultimos "dias" dias, contando hoy (1 = solo hoy).
        // Si hay mas de MaxEventosExportacion, van los mas recientes y el PDF lo avisa.
        // La exportacion queda registrada: sacar la bitacora del sistema es un hecho auditable.
        public static byte[] ExportarPdfUltimosDias(int dias)
        {
            BO_Usuario.ExigirPatente(PatenteVer);
            if (dias < 1 || dias > MaxDiasExportacion)
                throw new ExcepcionNegocio(Textos.T("ERR_BITACORA_DIAS", MaxDiasExportacion));

            var hasta = DateTime.Now;
            var desde = DateTime.Today.AddDays(-(dias - 1));
            var eventos = _dal.ListarDesde(desde, MaxEventosExportacion + 1);
            bool truncado = eventos.Count > MaxEventosExportacion;
            if (truncado) eventos.RemoveAt(eventos.Count - 1);

            var pdf = new Documentos.GeneradorPdfBitacora()
                .Generar(eventos, dias, desde, hasta, NombreUsuarioActual(), truncado);

            Log(TipoEventoBitacora.Sistema, "Bitacora",
                $"Exportación de bitácora a PDF: últimos {dias} día(s), {eventos.Count} evento(s)");
            return pdf;
        }
        public static System.Collections.Generic.List<string> ListarModulos() => _dal.ListarModulosDistintos();

        // Quien opera y desde que IP lo informa la GUI a traves de ContextoUsuario
        // (ver Auditoria.cs): la BO no lee la sesion web. Sin proveedor o fuera de
        // un request (Application_Start, hilos de fondo) no hay usuario ni IP.
        private static string NombreUsuarioActual() => ContextoUsuario.NombreUsuario;

        private static string IpClienteActual() => ContextoUsuario.IpCliente;

        private static string Truncar(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
