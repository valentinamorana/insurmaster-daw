using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public class BO_Backup
    {
        private readonly DAL_Backup _dal = new DAL_Backup();
        private readonly string _baseDatos = "CotizadorSeguros";
        private readonly string _directorio;   // null: la carpeta del servidor

        public BO_Backup() { }

        // Solo para las pruebas: otra base y otra carpeta, para que nunca hagan un backup
        // de la base real ni pisen sus archivos auto_<dia>.bak.
        internal BO_Backup(string baseDatos, string directorio)
        {
            _baseDatos = baseDatos;
            _directorio = directorio;
        }

        // Carpeta donde se guardan los backups: la default del SQL Server (la misma
        // que propone la pantalla de backup).
        public const string DirectorioRespaldo = @"C:\Backups\CotizadorSeguros";

        public string DirectorioBackup()
        {
            if (_directorio != null) return _directorio;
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

        // Piso del intervalo efectivo. Con el intervalo en 0 ("en todos los logins")
        // cualquiera que pudiera loguearse en bucle disparaba un BACKUP de la base
        // entera por pedido (disco, CPU y E/S del servidor). Como mucho uno por minuto.
        public static readonly TimeSpan IntervaloLoginMinimo = TimeSpan.FromMinutes(1);

        private readonly DAL_Configuracion _dalConfig = new DAL_Configuracion();

        // Minutos minimos entre dos backups de login (0 = en todos los logins, con el
        // piso de IntervaloLoginMinimo).
        public int IntervaloLoginMinutos()
        {
            try
            {
                return int.TryParse(_dalConfig.Obtener(ClaveIntervaloLogin), out var minutos)
                       && minutos >= 0 && minutos <= IntervaloLoginMaximo
                    ? minutos : IntervaloLoginPorDefecto;
            }
            catch (SqlException) { return IntervaloLoginPorDefecto; }
        }

        // Intervalo que realmente se aplica (el configurado, con el piso).
        private TimeSpan IntervaloLoginEfectivo()
        {
            var configurado = TimeSpan.FromMinutes(IntervaloLoginMinutos());
            return configurado < IntervaloLoginMinimo ? IntervaloLoginMinimo : configurado;
        }

        public void GuardarIntervaloLogin(int minutos)
        {
            BO_Usuario.ExigirWebmasterConfiable("intervalo del backup al iniciar sesión");
            if (minutos < 0 || minutos > IntervaloLoginMaximo)
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_INTERVALO", IntervaloLoginMaximo));
            var anterior = IntervaloLoginMinutos();
            try
            {
                GuardarConfiguracion(ClaveIntervaloLogin, minutos.ToString());
            }
            catch (SqlException ex)
            {
                // Antes la SqlException (por ejemplo, la tabla Configuracion no
                // existe tras restaurar un backup viejo y la cuenta de la app no la
                // puede crear) llegaba sin atrapar a la pagina.
                Trace.TraceError("[Backup] no se pudo guardar el intervalo: " + ex.Message);
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_INTERVALO_GUARDAR"));
            }
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                $"Intervalo del backup al iniciar sesión: {anterior} -> {minutos} minutos",
                SeveridadBitacora.Info);
        }

        // Si la tabla falta (base restaurada de antes de que existiera), se crea y
        // se reintenta una vez.
        private void GuardarConfiguracion(string clave, string valor)
        {
            try { _dalConfig.Guardar(clave, valor, Auditoria.UsuarioActual()); }
            catch (SqlException)
            {
                _dalConfig.AsegurarTabla();
                _dalConfig.Guardar(clave, valor, Auditoria.UsuarioActual());
            }
        }

        internal bool TocaBackupDeLogin(DateTime? ultimo) =>
            !ultimo.HasValue || DateTime.Now - ultimo.Value >= IntervaloLoginEfectivo();

        // ---- Orquestacion del backup del login ----
        // Antes la decidia Login.aspx.cs (que hacer, que mensaje armar, que ve cada
        // rol); ahora la GUI solo muestra el aviso que devuelve esto. Mismo
        // comportamiento y mismos textos:
        //  - Con la integridad comprometida no se hace (no se guarda como punto de
        //    restauracion una base adulterada) y no hay aviso.
        //  - Si falla no corta el ingreso: se avisa en el Dashboard.
        //  - La ruta del archivo y el detalle de un error solo los ve el webmaster
        //    (es quien administra los backups); el resto ve un aviso sin datos del
        //    servidor. El "salteado" solo se le informa al webmaster.
        public ResultadoBackupLogin BackupAlIniciarSesion(bool esWebmaster)
        {
            if (VerificadorIntegridad.Comprometido) return ResultadoBackupLogin.SinAviso;
            try
            {
                DateTime? anterior = null;
                try { anterior = UltimoBackup(); }
                catch (SqlException) { /* sin historial: igual se hace el backup */ }

                var path = BackupAutomaticoExclusivo(OrigenBackup.Login, TocaBackupDeLogin, out var estado);
                if (estado == EstadoBackupAutomatico.EnCurso)
                    return esWebmaster
                        ? new ResultadoBackupLogin(TipoAvisoBackup.Salteado, Textos.T("BACKUP_MSG_AUTO_EN_CURSO"))
                        : ResultadoBackupLogin.SinAviso;
                if (path == null)
                {
                    // El ultimo backup es mas nuevo que el intervalo: no se repite.
                    if (esWebmaster && anterior.HasValue)
                        return new ResultadoBackupLogin(TipoAvisoBackup.Salteado, Textos.T("BACKUP_MSG_AUTO_SALTEADO",
                            HaceCuanto(anterior.Value), (int)IntervaloLoginEfectivo().TotalMinutes));
                    return ResultadoBackupLogin.SinAviso;
                }

                string aviso;
                if (esWebmaster)
                    aviso = anterior.HasValue
                        ? Textos.T("BACKUP_MSG_AUTO_OK", path, HaceCuanto(anterior.Value))
                        : Textos.T("BACKUP_MSG_AUTO_PRIMERO", path);
                else
                    aviso = anterior.HasValue
                        ? Textos.T("BACKUP_MSG_AUTO_OK_USUARIO", HaceCuanto(anterior.Value))
                        : Textos.T("BACKUP_MSG_AUTO_PRIMERO_USUARIO");
                return new ResultadoBackupLogin(TipoAvisoBackup.Realizado, aviso);
            }
            catch (Exception ex)
            {
                Trace.TraceError("[Backup automatico] " + ex.GetType().Name + ": " + ex.Message);
                // Un error de negocio ya viene traducido; cualquier otro (SQL, IO) sale
                // generico para no filtrar detalles del servidor.
                var detalle = ex is ExcepcionNegocio ? ex.Message : Textos.T("ERROR_MSG_INESPERADO");
                return new ResultadoBackupLogin(TipoAvisoBackup.Error, esWebmaster
                    ? Textos.T("BACKUP_MSG_AUTO_ERROR", detalle)
                    : Textos.T("BACKUP_MSG_AUTO_ERROR_USUARIO"));
            }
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
        // Decide si toca con el lock entre procesos tomado: devuelve la ruta, o null
        // si todavia no tocaba u otro proceso esta haciendo un backup automatico.
        public string HacerBackupProgramado() =>
            // Primero la fecha del proximo y despues la hora: sin ningun backup el proximo es
            // "ahora", y al reves quedaba un instante en el futuro y no se hacia nunca.
            BackupAutomaticoExclusivo(OrigenBackup.Programado,
                ultimo => ProximoBackupAutomatico(ultimo) <= DateTime.Now, out _);

        // ---- Backups automaticos: uno por vez entre todos los procesos ----
        // Recurso del applock (ver DAL_Backup.ConLockExclusivo). Login y programado
        // comparten el mismo: escriben el mismo archivo rotativo.
        internal const string RecursoBackupAutomatico = "InsurMaster:BackupAutomatico";

        private enum EstadoBackupAutomatico { Realizado, NoTocaba, EnCurso }

        // La decision ("toca?") se toma DENTRO del lock y contra el historial de msdb:
        // si dos logins llegan juntos, el segundo espera a nada (timeout 0) y se
        // saltea; si llega justo despues, ve el backup del primero y no repite.
        private string BackupAutomaticoExclusivo(OrigenBackup origen, Func<DateTime?, bool> toca,
                                                 out EstadoBackupAutomatico estado)
        {
            string path = null;
            var resultado = EstadoBackupAutomatico.NoTocaba;
            var obtenido = _dal.ConLockExclusivo(RecursoBackupAutomatico, () =>
            {
                if (!toca(UltimoBackup())) return;
                path = EjecutarBackupFull(DirectorioBackup(), origen);
                resultado = EstadoBackupAutomatico.Realizado;
            });
            estado = obtenido ? resultado : EstadoBackupAutomatico.EnCurso;
            return path;
        }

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

        // Backup manual (boton "Ejecutar backup"): solo el webmaster, verificado en
        // la BO ademas de en la pagina. Los automaticos (login de cualquier rol y el
        // reloj sin sesion) no pasan por aca, sino por BackupAutomaticoExclusivo.
        public string HacerBackupFull(string directorio)
        {
            BO_Usuario.ExigirWebmasterConfiable("backup manual");
            return EjecutarBackupFull(directorio, OrigenBackup.Manual);
        }

        private string EjecutarBackupFull(string directorio, OrigenBackup origen)
        {
            if (string.IsNullOrWhiteSpace(directorio))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_DIRECTORIO"));
            directorio = directorio.Trim();
            // Sin ".." (salir de la carpeta elegida hacia otra, ej. la de la base).
            if (System.Linq.Enumerable.Any(directorio.Split('\\', '/'), parte => parte == ".."))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_RUTA_RELATIVA"));
            // Una ruta de red (\equipo\carpeta) sacaria la base entera del servidor
            // y expondria la cuenta de SQL Server al equipo de destino.
            if (directorio.TrimStart().StartsWith(@"\\") || directorio.TrimStart().StartsWith("//"))
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_SOLO_LOCAL"));

            var nombre = origen == OrigenBackup.Manual
                ? $"manual_{DateTime.Now:yyyyMMdd_HHmmss_fff}.bak"   // con milesimas: dos en el mismo segundo se pisaban
                : NombreArchivoAutomatico(DateTime.Now);
            var separador = directorio.Contains("/") ? "/" : "\\";
            var pathCompleto = directorio.TrimEnd('\\', '/') + separador + nombre;

            // Limite de ruta de Windows (y del historial de backups de msdb).
            if (pathCompleto.Length > 259)
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_RUTA_LARGA"));

            // La carpeta propuesta por la app no existe en una PC nueva: se crea (solo esa;
            // una elegida a mano tiene que existir). Si no se puede, el backup avisa.
            if (string.Equals(directorio.TrimEnd('\\', '/'), DirectorioRespaldo, StringComparison.OrdinalIgnoreCase))
            {
                try { System.IO.Directory.CreateDirectory(DirectorioRespaldo); }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    Trace.TraceWarning("[Backup] no se pudo crear la carpeta: " + ex.Message);
                }
            }

            try { _dal.EjecutarBackupFull(pathCompleto, _baseDatos); }
            catch (SqlException ex)
            {
                // El motivo real (carpeta inexistente, sin permisos de la cuenta de
                // SQL Server) es lo unico que le sirve al webmaster para resolverlo;
                // antes veia "error inesperado".
                Trace.TraceError("[Backup] " + ex.Message);
                throw new ExcepcionNegocio(Textos.T("ERR_BACKUP_FALLO", MotivoLegible(ex)));
            }

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                (origen == OrigenBackup.Login ? "Backup automático al iniciar sesión en "
                    : origen == OrigenBackup.Programado ? "Backup programado (cada 24 h) en "
                    : "Backup manual ejecutado por webmaster en ") + pathCompleto,
                SeveridadBitacora.Info);

            return pathCompleto;
        }

        // Error 3201: no se puede abrir el dispositivo (carpeta inexistente o sin
        // permiso de escritura para la cuenta de servicio de SQL Server).
        private static string MotivoLegible(SqlException ex)
        {
            foreach (SqlError e in ex.Errors)
                if (e.Number == 3201) return Textos.T("ERR_BACKUP_CARPETA");
            return Textos.T("ERR_BACKUP_MOTOR", ex.Number);
        }

        public List<BackupInfo> Listar() => _dal.Listar(_baseDatos);

        public string ObtenerDirectorioDefault() => _dal.ObtenerDirectorioDefault();
    }

    // Que paso con el backup del login, para que la GUI muestre el aviso. Texto
    // null = no hay nada que avisar.
    public enum TipoAvisoBackup { Ninguno, Salteado, Realizado, Error }

    public sealed class ResultadoBackupLogin
    {
        public static readonly ResultadoBackupLogin SinAviso = new ResultadoBackupLogin(TipoAvisoBackup.Ninguno, null);

        public ResultadoBackupLogin(TipoAvisoBackup tipo, string texto)
        {
            Tipo = tipo;
            Texto = texto;
        }

        public TipoAvisoBackup Tipo { get; }
        public string Texto { get; }
        public bool HayAviso => !string.IsNullOrEmpty(Texto);
    }
}
