using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Backup
    {
        private readonly DAL_Backup _dal = new DAL_Backup();

        // Carpeta donde se guardan los backups: la default del SQL Server (la misma
        // que propone la pantalla de backup).
        public const string DirectorioRespaldo = @"C:\Backups\CotizadorSeguros";

        public string DirectorioBackup()
        {
            try { return ObtenerDirectorioDefault() ?? DirectorioRespaldo; }
            catch { return DirectorioRespaldo; }
        }

        // ---- Backup al iniciar sesion ----
        // Snapshot al iniciar sesion (cualquier rol): el mismo backup que el boton
        // "Ejecutar backup", en la misma carpeta. Para no hacer uno por cada login, se
        // saltea si el ultimo backup es mas nuevo que el intervalo configurado.

        public const string ClaveIntervaloLogin = "BACKUP_LOGIN_INTERVALO_MINUTOS";
        public const int IntervaloLoginPorDefecto = 60;
        public const int IntervaloLoginMaximo = 1440;

        private readonly DAL_Configuracion _dalConfig = new DAL_Configuracion();

        // Minutos minimos entre dos backups de login (0 = en todos los logins).
        public int IntervaloLoginMinutos()
        {
            try
            {
                return int.TryParse(_dalConfig.Obtener(ClaveIntervaloLogin), out var minutos)
                       && minutos >= 0 && minutos <= IntervaloLoginMaximo
                    ? minutos : IntervaloLoginPorDefecto;
            }
            catch (System.Data.SqlClient.SqlException) { return IntervaloLoginPorDefecto; }
        }

        public void GuardarIntervaloLogin(int minutos)
        {
            if (minutos < 0 || minutos > IntervaloLoginMaximo)
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_INTERVALO", IntervaloLoginMaximo));
            var anterior = IntervaloLoginMinutos();
            _dalConfig.Guardar(ClaveIntervaloLogin, minutos.ToString(), Auditoria.UsuarioActual());
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                $"Intervalo del backup al iniciar sesion: {anterior} -> {minutos} minutos",
                SeveridadBitacora.Info);
        }

        // Devuelve la ruta del backup, o null si se salteo porque el ultimo es reciente.
        public string HacerBackupAlIniciarSesion()
        {
            var ultimo = UltimoBackup();
            if (ultimo.HasValue && DateTime.Now - ultimo.Value < TimeSpan.FromMinutes(IntervaloLoginMinutos()))
                return null;
            return HacerBackupFull(DirectorioBackup(), OrigenBackup.Login);
        }

        // Los backups automaticos (login y reloj de 24 h) rotan sobre 7 archivos, uno
        // por dia de la semana, y cada uno se pisa (BACKUP ... WITH INIT) con el ultimo
        // backup de ese dia: el disco queda acotado y siempre hay un punto de
        // restauracion por cada uno de los ultimos 7 dias. Los manuales no rotan.
        private static readonly string[] DiasArchivo =
            { "domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado" };

        public static string NombreArchivoAutomatico(DateTime fecha) =>
            "auto_" + DiasArchivo[(int)fecha.DayOfWeek] + ".bak";

        // Backup del reloj de BackupProgramado (cada 24 h), tambien el mismo backup.
        public string HacerBackupProgramado() => HacerBackupFull(DirectorioBackup(), OrigenBackup.Programado);

        // Cada cuanto tiene que haber un backup, como minimo.
        public static readonly TimeSpan IntervaloBackupAutomatico = TimeSpan.FromHours(24);

        // Cuando le toca al proximo backup automatico (ahora mismo si no hay ninguno).
        public static DateTime ProximoBackupAutomatico(DateTime? ultimo) =>
            ultimo.HasValue ? ultimo.Value + IntervaloBackupAutomatico : DateTime.Now;

        // Fecha del ultimo backup registrado (null si no hay ninguno).
        public DateTime? UltimoBackup() => Listar().Select(b => (DateTime?)b.FechaBackup).Max();

        // "hace 5 minutos", "hace 2 horas", "hace 3 días".
        public static string HaceCuanto(DateTime fecha)
        {
            var lapso = DateTime.Now - fecha;
            if (lapso.TotalMinutes < 1) return Textos.T("BACKUP_HACE_MENOS_MINUTO");
            if (lapso.TotalHours < 1) return Textos.T("BACKUP_HACE_MINUTOS", (int)lapso.TotalMinutes);
            if (lapso.TotalDays < 1) return Textos.T("BACKUP_HACE_HORAS", (int)lapso.TotalHours);
            return Textos.T("BACKUP_HACE_DIAS", (int)lapso.TotalDays);
        }

        public enum OrigenBackup { Manual, Login, Programado }

        public string HacerBackupFull(string directorio, OrigenBackup origen = OrigenBackup.Manual)
        {
            if (string.IsNullOrWhiteSpace(directorio))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_DIRECTORIO"));
            // Una ruta de red (\equipo\carpeta) sacaria la base entera del servidor
            // y expondria la cuenta de SQL Server al equipo de destino.
            if (directorio.TrimStart().StartsWith(@"\\") || directorio.TrimStart().StartsWith("//"))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_SOLO_LOCAL"));

            var nombre = origen == OrigenBackup.Manual
                ? $"manual_{DateTime.Now:yyyyMMdd_HHmmss}.bak"
                : NombreArchivoAutomatico(DateTime.Now);
            var separador = directorio.Contains("/") ? "/" : "\\";
            var pathCompleto = directorio.TrimEnd('\\', '/') + separador + nombre;

            // Limite de ruta de Windows (y del historial de backups de msdb).
            if (pathCompleto.Length > 259)
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_RUTA_LARGA"));

            try { _dal.EjecutarBackupFull(pathCompleto); }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // El motivo real (carpeta inexistente, sin permisos de la cuenta de
                // SQL Server) es lo unico que le sirve al webmaster para resolverlo;
                // antes veia "error inesperado".
                System.Diagnostics.Trace.TraceError("[Backup] " + ex.Message);
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_FALLO", MotivoLegible(ex)));
            }

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                (origen == OrigenBackup.Login ? "Backup automatico al iniciar sesion en "
                    : origen == OrigenBackup.Programado ? "Backup programado (cada 24 h) en "
                    : "Backup manual ejecutado por webmaster en ") + pathCompleto,
                SeveridadBitacora.Info);

            return pathCompleto;
        }

        // Error 3201: no se puede abrir el dispositivo (carpeta inexistente o sin
        // permiso de escritura para la cuenta de servicio de SQL Server).
        private static string MotivoLegible(System.Data.SqlClient.SqlException ex)
        {
            foreach (System.Data.SqlClient.SqlError e in ex.Errors)
                if (e.Number == 3201) return Textos.T("ERR_BACKUP_CARPETA");
            return Textos.T("ERR_BACKUP_MOTOR", ex.Number);
        }

        public List<BackupInfo> Listar() => _dal.Listar();

        public string ObtenerDirectorioDefault() => _dal.ObtenerDirectorioDefault();
    }
}
