using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Text.RegularExpressions;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Deteccion de actividad sospechosa en el login (RF-03).
    //  1. Muchos fallos desde una IP contra varios usuarios en poco tiempo: la IP se
    //     bloquea un rato (tabla BloqueoIp) y queda un evento Critical.
    //  2. Login exitoso despues de 3 o mas fallos seguidos del mismo usuario: Warning.
    //  3. Nombre de usuario con patrones de inyeccion SQL: Warning (solo deteccion;
    //     el login ya usa parametros y no es vulnerable).
    // Los umbrales estan en Configuracion (como BACKUP_LOGIN_INTERVALO_MINUTOS), con
    // valores por defecto razonables.
    public static class DetectorActividadSospechosa
    {
        public const string ClaveFallosIp = "SEGURIDAD_IP_FALLOS";
        public const string ClaveUsuariosIp = "SEGURIDAD_IP_USUARIOS";
        public const string ClaveVentanaMinutos = "SEGURIDAD_IP_VENTANA_MINUTOS";
        public const string ClaveBloqueoMinutos = "SEGURIDAD_IP_BLOQUEO_MINUTOS";

        public const int FallosIpPorDefecto = 10;
        public const int UsuariosIpPorDefecto = 3;
        public const int VentanaMinutosPorDefecto = 5;
        public const int BloqueoMinutosPorDefecto = 15;
        public const int FallosAntesDeExitoSospechoso = 3;

        private static readonly DAL_BloqueoIp _dalBloqueo = new DAL_BloqueoIp();
        private static readonly DAL_IntentoLogin _dalIntentos = new DAL_IntentoLogin();
        private static readonly DAL_Configuracion _dalConfig = new DAL_Configuracion();

        // Reloj del detector. Las pruebas lo adelantan para ver vencer un bloqueo.
        internal static Func<DateTime> Ahora = () => DateTime.Now;

        // ---- Umbrales ----

        public static int FallosIp => Leer(ClaveFallosIp, FallosIpPorDefecto, 2, 1000);
        public static int UsuariosIp => Leer(ClaveUsuariosIp, UsuariosIpPorDefecto, 1, 100);
        public static int VentanaMinutos => Leer(ClaveVentanaMinutos, VentanaMinutosPorDefecto, 1, 1440);
        public static int BloqueoMinutos => Leer(ClaveBloqueoMinutos, BloqueoMinutosPorDefecto, 1, 10080);

        // Un valor faltante, invalido o fuera de rango usa el valor por defecto.
        private static int Leer(string clave, int porDefecto, int minimo, int maximo)
        {
            try
            {
                return int.TryParse(_dalConfig.Obtener(clave), out var valor) && valor >= minimo && valor <= maximo
                    ? valor : porDefecto;
            }
            catch (SqlException) { return porDefecto; }
        }

        // ---- Regla 1: IP bloqueada ----

        // Lo consulta el login antes de buscar al usuario. Si no se puede consultar
        // (base caida) no se bloquea: el resto del login decide.
        internal static bool IpBloqueada(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return false;
            try { return _dalBloqueo.EstaBloqueada(ip, Ahora()); }
            catch (Exception ex)
            {
                Trace.TraceError("DetectorActividadSospechosa.IpBloqueada fallo: " + ex.Message);
                return false;
            }
        }

        // ---- Despues de registrar un intento (BO_IntentoLogin.Registrar) ----
        // Nunca corta el login: cualquier error va a Trace.
        internal static void TrasIntento(IntentoLogin intento)
        {
            try
            {
                if (PareceInyeccion(intento.NombreIngresado))
                    BO_Bitacora.Log(TipoEventoBitacora.ActividadSospechosa, BO_Usuario.ModuloSeguridad,
                        $"Posible intento de inyeccion en el nombre de usuario del login (IP {intento.Ip ?? "-"}): \"{Recortar(intento.NombreIngresado, 100)}\"",
                        SeveridadBitacora.Warning);

                if (intento.Exitoso)
                    EvaluarExitoTrasFallos(intento);
                else if (intento.Motivo != MotivoIntentoLogin.IpBloqueada)
                    EvaluarIp(intento.Ip);
            }
            catch (Exception ex)
            {
                Trace.TraceError("DetectorActividadSospechosa.TrasIntento fallo: " + ex);
            }
        }

        private static void EvaluarIp(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return;
            var ahora = Ahora();
            var ventana = VentanaMinutos;
            _dalIntentos.ContarFallosPorIp(ip, ahora.AddMinutes(-ventana), out var fallos, out var usuarios);
            if (fallos < FallosIp || usuarios < UsuariosIp) return;

            var minutos = BloqueoMinutos;
            var motivo = $"{fallos} intentos fallidos contra {usuarios} usuarios distintos en {ventana} minutos";
            var id = _dalBloqueo.AltaSiNoEstaBloqueada(ip, ahora, ahora.AddMinutes(minutos), motivo);
            if (!id.HasValue) return;   // ya estaba bloqueada

            BO_Bitacora.Log(TipoEventoBitacora.ActividadSospechosa, BO_Usuario.ModuloSeguridad,
                $"IP {ip} bloqueada por {minutos} minutos: {motivo}", SeveridadBitacora.Critical);
        }

        private static void EvaluarExitoTrasFallos(IntentoLogin intento)
        {
            if (!intento.UsuarioId.HasValue || intento.Id <= 0) return;
            var fallos = _dalIntentos.FallosConsecutivosAntesDe(intento.UsuarioId.Value, intento.Id);
            if (fallos < FallosAntesDeExitoSospechoso) return;
            BO_Bitacora.Log(TipoEventoBitacora.ActividadSospechosa, BO_Usuario.ModuloSeguridad,
                $"Login exitoso de {intento.NombreIngresado} despues de {fallos} intentos fallidos seguidos (IP {intento.Ip ?? "-"})",
                SeveridadBitacora.Warning);
        }

        // ---- Regla 3: patrones de inyeccion SQL ----
        // Comilla, comentario (-- o /*), punto y coma, OR 1=1 (con o sin comillas) y UNION SELECT.
        private static readonly Regex RxInyeccion = new Regex(
            @"'|--|;|/\*|\bOR\s+'?\d+'?\s*=\s*'?\d+|\bUNION\s+(ALL\s+)?SELECT\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

        public static bool PareceInyeccion(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return false;
            try { return RxInyeccion.IsMatch(nombre); }
            catch (RegexMatchTimeoutException) { return true; }
        }

        // ---- Para el webmaster (SeguridadUsuarios.aspx, dashboard) ----

        public static List<BloqueoIp> ListarBloqueos(int dias = 7)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            return _dalBloqueo.Listar(Ahora(), dias);
        }

        public static void LevantarBloqueo(int id)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            if (!_dalBloqueo.Levantar(id, Ahora(), Auditoria.UsuarioActual()))
                throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_IP_NO_VIGENTE"));
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                $"Bloqueo de IP #{id} levantado por {ContextoUsuario.NombreUsuario ?? "#" + Auditoria.UsuarioActual()}",
                SeveridadBitacora.Warning);
        }

        // Indicadores del dashboard: eventos sospechosos de hoy e IP bloqueadas ahora.
        public static void Indicadores(out int sospechososHoy, out int ipsBloqueadas)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            var ahora = Ahora();
            sospechososHoy = BO_Bitacora.Listar(new FiltroBitacora
            {
                TipoEvento = TipoEventoBitacora.ActividadSospechosa,
                Desde = ahora.Date,
                TamanioPagina = 1
            }).TotalRegistros;
            ipsBloqueadas = _dalBloqueo.ContarVigentes(ahora);
        }

        private static string Recortar(string s, int max) =>
            string.IsNullOrEmpty(s) || s.Length <= max ? s : s.Substring(0, max) + "...";
    }
}
