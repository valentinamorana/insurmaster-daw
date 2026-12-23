using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Sesiones activas (M-06). Antes la sesion vivia solo en memoria (Session de
    // ASP.NET + la cookie IM_Auth) y no habia forma de ver quien estaba conectado ni
    // de echar a alguien. Ahora cada login deja una fila en SesionActiva y cada pedido
    // controla que siga abierta: el webmaster (o el propio usuario, desde otra sesion)
    // la puede cerrar y el que la usaba queda afuera en su proximo pedido.
    public class BO_SesionActiva
    {
        // La pantalla de sesiones esta en Seguridad de usuarios, que es del webmaster.
        public const string Patente = BO_Usuario.PatenteBloquearUsuario;

        // El ultimo acceso se graba como mucho una vez por minuto: cada grabacion
        // vuelve a sellar la fila y el DVV de la tabla.
        public static readonly TimeSpan IntervaloAcceso = TimeSpan.FromMinutes(1);

        internal static Func<DateTime> Ahora = () => DateTime.Now;

        private readonly DAL_SesionActiva _dal = new DAL_SesionActiva();

        // SHA-256 (hex) del token de la cookie: es lo unico que se guarda.
        public static string HashToken(string token)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? ""));
                var sb = new StringBuilder(64);
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ---- Ciclo de vida (lo usa SesionSeguridad, en la GUI) ----

        // Al iniciar sesion (despues del doble factor, si corresponde).
        public int Abrir(int usuarioId, string token, string navegador)
        {
            if (string.IsNullOrEmpty(token)) throw new ArgumentException("Falta el token de la sesion.", nameof(token));
            var ip = IpCliente.Normalizar(ContextoUsuario.IpCliente);
            return _dal.Abrir(usuarioId, HashToken(token), ip, navegador, AlSegundo(Ahora()));
        }

        // Una sesion sigue valida si su fila existe con ese token, esta abierta y no
        // vencio por inactividad. Si vencio, se cierra aca. Si paso mas de un minuto
        // desde el ultimo acceso registrado, se registra este.
        public bool Validar(int sesionId, string token)
        {
            if (sesionId <= 0 || string.IsNullOrEmpty(token)) return false;
            var s = _dal.ObtenerParaValidar(sesionId, HashToken(token));
            if (s == null || !s.Abierta) return false;
            var ahora = AlSegundo(Ahora());
            // Si SesionActiva fue alterada por fuera, las escrituras se rechazan
            // (IntegridadComprometidaException): la sesion se valida igual con lo leido,
            // para que el webmaster pueda llegar a Mantenimiento y restaurar.
            if (Vencida(s.UltimoAcceso, ahora))
            {
                try { _dal.Cerrar(s.Id, ahora, null, MotivoCierreSesion.Vencimiento); }
                catch (IntegridadComprometidaException) { }
                return false;
            }
            if (ahora - s.UltimoAcceso >= IntervaloAcceso)
            {
                try { _dal.RegistrarAcceso(s.Id, ahora); }
                catch (IntegridadComprometidaException) { }
            }
            return true;
        }

        // Inactividad: el tiempo de sesion del webmaster (RF-09) mas el minuto en que el
        // ultimo acceso puede no haberse grabado.
        internal static bool Vencida(DateTime ultimoAcceso, DateTime ahora) =>
            ahora - ultimoAcceso > TimeSpan.FromMinutes(BO_Configuracion.SesionMinutos) + IntervaloAcceso;

        // Cierre de la propia sesion: logout, vencimiento de la sesion de ASP.NET o
        // sesion invalidada. No pide patente: es la sesion de quien llama (la GUI pasa
        // el Id que guardo al iniciarla). No falla si ya estaba cerrada.
        public void CerrarPropia(int sesionId, MotivoCierreSesion motivo)
        {
            if (sesionId <= 0) return;
            try
            {
                var por = motivo == MotivoCierreSesion.Logout ? Auditoria.UsuarioActual() : null;
                _dal.Cerrar(sesionId, AlSegundo(Ahora()), por, motivo);
            }
            catch (Exception ex)
            {
                // El cierre de la sesion en memoria sigue igual; la fila la cierra el
                // control de inactividad.
                Trace.TraceError("BO_SesionActiva.CerrarPropia fallo: " + ex.Message);
            }
        }

        // ---- Pantalla del webmaster (Seguridad de usuarios) ----

        public List<SesionActiva> ListarAbiertas()
        {
            BO_Usuario.ExigirPatente(Patente);
            CerrarInactivas();
            return _dal.ListarAbiertas(null);
        }

        public void CerrarForzado(int sesionId)
        {
            BO_Usuario.ExigirPatente(Patente);
            var s = _dal.ObtenerPorId(sesionId);
            if (s == null || !s.Abierta || !_dal.Cerrar(s.Id, AlSegundo(Ahora()), Auditoria.UsuarioActual(), MotivoCierreSesion.Forzado))
                throw new ExcepcionNegocio(Textos.T("ERR_SESION_YA_CERRADA"));
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                $"Sesión #{s.Id} de {s.NombreUsuario} cerrada por {NombreActor()}", SeveridadBitacora.Warning);
        }

        public int CerrarTodasDeUsuario(int usuarioId)
        {
            BO_Usuario.ExigirPatente(Patente);
            var u = new DAL_Usuario().ObtenerPorId(usuarioId);
            if (u == null) throw new ExcepcionNegocio(Textos.T("ERR_USUARIO_NO_EXISTE"));
            var cerradas = _dal.CerrarDeUsuario(usuarioId, null, AlSegundo(Ahora()), Auditoria.UsuarioActual(), MotivoCierreSesion.Forzado);
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                $"Se cerraron {cerradas} sesiones de {u.NombreUsuario} por {NombreActor()}", SeveridadBitacora.Warning);
            return cerradas;
        }

        // ---- Mis sesiones: cada usuario ve las suyas y puede cerrar las otras ----

        public List<SesionActiva> ListarPropias()
        {
            var actor = ExigirActor();
            CerrarInactivas();
            return _dal.ListarAbiertas(actor);
        }

        // Cierra otra sesion propia (no la actual: para esa esta "Salir").
        public void CerrarPropiaOtra(int sesionId, int sesionActualId)
        {
            var actor = ExigirActor();
            var s = _dal.ObtenerPorId(sesionId);
            // Una sesion de otro usuario se contesta igual que una inexistente.
            if (s == null || s.UsuarioId != actor || !s.Abierta) throw new ExcepcionNegocio(Textos.T("ERR_SESION_YA_CERRADA"));
            if (s.Id == sesionActualId) throw new ExcepcionNegocio(Textos.T("ERR_SESION_ACTUAL"));
            if (!_dal.Cerrar(s.Id, AlSegundo(Ahora()), actor, MotivoCierreSesion.Forzado))
                throw new ExcepcionNegocio(Textos.T("ERR_SESION_YA_CERRADA"));
            BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                $"{NombreActor()} cerró su sesión #{s.Id} desde otra sesión", SeveridadBitacora.Info);
        }

        public int CerrarPropiasOtras(int sesionActualId)
        {
            var actor = ExigirActor();
            var cerradas = _dal.CerrarDeUsuario(actor, sesionActualId, AlSegundo(Ahora()), actor, MotivoCierreSesion.Forzado);
            if (cerradas > 0)
                BO_Bitacora.Log(TipoEventoBitacora.Modificacion, BO_Usuario.ModuloSeguridad,
                    $"{NombreActor()} cerró sus otras {cerradas} sesiones", SeveridadBitacora.Info);
            return cerradas;
        }

        // ---- Cierres que disparan otras operaciones (bloqueo, contrasena, baja) ----

        // Lo llaman BO_Usuario y BO_RecuperacionClave despues de confirmar su cambio. Si
        // falla, el cambio sigue valiendo: las sesiones igual se invalidan en memoria por
        // el sello del usuario (SesionSeguridad), y aca solo se registra.
        internal static int CerrarTodas(int usuarioId, MotivoCierreSesion motivo, int? excepto = null)
        {
            try
            {
                return new DAL_SesionActiva().CerrarDeUsuario(usuarioId, excepto, AlSegundo(Ahora()), Auditoria.UsuarioActual(), motivo);
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_SesionActiva.CerrarTodas fallo: " + ex.Message);
                return 0;
            }
        }

        // Las que pasaron el tiempo de inactividad (sus usuarios ya no vuelven: el
        // control de cada pedido no las alcanza).
        internal int CerrarInactivas()
        {
            var ahora = AlSegundo(Ahora());
            return _dal.CerrarInactivas(ahora - TimeSpan.FromMinutes(BO_Configuracion.SesionMinutos) - IntervaloAcceso, ahora);
        }

        // ---- Presentacion ----

        // "Chrome en Windows": lo que se muestra del navegador (se guarda el texto completo).
        public static string DescribirNavegador(string agente)
        {
            if (string.IsNullOrWhiteSpace(agente)) return "-";
            string nav;
            if (agente.Contains("Edg/")) nav = "Edge";
            else if (agente.Contains("OPR/") || agente.Contains("Opera")) nav = "Opera";
            else if (agente.Contains("Firefox/")) nav = "Firefox";
            else if (agente.Contains("Chrome/")) nav = "Chrome";
            else if (agente.Contains("Safari/")) nav = "Safari";
            else nav = Textos.T("SESIONES_LBL_OTRO_NAVEGADOR");

            string so = null;
            if (agente.Contains("Windows")) so = "Windows";
            else if (agente.Contains("Android")) so = "Android";
            else if (agente.Contains("iPhone") || agente.Contains("iPad")) so = "iOS";
            else if (agente.Contains("Mac OS")) so = "macOS";
            else if (agente.Contains("Linux")) so = "Linux";
            return so == null ? nav : Textos.T("SESIONES_LBL_NAVEGADOR", nav, so);
        }

        private static int ExigirActor()
        {
            var actor = Auditoria.UsuarioActual();
            if (!actor.HasValue) throw new ExcepcionNegocio(Textos.T("ERR_SIN_PERMISO"));
            return actor.Value;
        }

        private static string NombreActor() => ContextoUsuario.NombreUsuario ?? "#" + Auditoria.UsuarioActual();

        // Las columnas son DATETIME (3 ms): se guarda al segundo para que la fecha leida
        // sea la misma que la escrita.
        private static DateTime AlSegundo(DateTime d) => d.AddTicks(-(d.Ticks % TimeSpan.TicksPerSecond));
    }
}
