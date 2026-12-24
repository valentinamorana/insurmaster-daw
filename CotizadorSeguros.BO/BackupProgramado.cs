using System;
using System.Diagnostics;
using System.Threading;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Reloj de backups: garantiza que haya un backup como minimo cada 24 h aunque
    // ningun webmaster inicie sesion. Arranca con la aplicacion (Global.asax) y
    // cada hora se fija en el historial de backups de SQL Server cuando fue el
    // ultimo; si paso el intervalo, hace el mismo backup que el boton "Ejecutar
    // backup", en la misma carpeta. Como mide contra el historial y no contra un
    // contador en memoria, cualquier backup (manual, del login o de los jobs del
    // Agent) reinicia el reloj, y un reinicio de la app no lo pierde: al arrancar
    // revisa enseguida y, si quedo uno atrasado, lo hace.
    public static class BackupProgramado
    {
        public static readonly TimeSpan Revision = TimeSpan.FromHours(1);
        private static readonly TimeSpan PrimeraRevision = TimeSpan.FromMinutes(1);

        private static Timer _reloj;
        private static int _enCurso;
        private static DateTime _ultimoErrorRegistrado = DateTime.MinValue;

        public static void Iniciar()
        {
            if (_reloj != null) return;
            _reloj = new Timer(_ => Revisar(), null, PrimeraRevision, Revision);
        }

        public static void Detener()
        {
            _reloj?.Dispose();
            _reloj = null;
        }

        // Devuelve la ruta del backup si hizo uno, null si todavia no tocaba (o si
        // otro proceso estaba haciendo un backup automatico). Corre sin sesion: los
        // backups automaticos no exigen WEBMASTER (ver BO_Backup).
        public static string Revisar() => Revisar(new BO_Backup());

        internal static string Revisar(BO_Backup backup)
        {
            // Una revision por vez (el timer no espera a que termine la anterior).
            if (Interlocked.CompareExchange(ref _enCurso, 1, 0) != 0) return null;
            try
            {
                // Con la integridad comprometida no se respalda: el backup quedaria
                // como un punto de restauracion "bueno" de una base adulterada.
                VerificadorIntegridad.VerificarSiVencida();
                if (VerificadorIntegridad.Comprometido)
                {
                    Trace.TraceWarning("[BackupProgramado] integridad comprometida: se omite el backup.");
                    return null;
                }

                // El "toca?" y el backup corren con un applock de SQL Server tomado
                // (BO_Backup.HacerBackupProgramado): el Interlocked de arriba solo
                // ordena este proceso, y con web garden o un reciclado solapado de
                // IIS hay otro reloj igual en otro proceso. Si el lock lo tiene otro
                // (o un login esta haciendo su backup), esta revision se saltea.
                return backup.HacerBackupProgramado();
            }
            catch (Exception ex)
            {
                Trace.TraceError("[BackupProgramado] " + ex);
                // Se reintenta en la proxima revision; a la bitacora va como mucho una
                // vez por intervalo para no llenarla con el mismo error cada hora.
                if (DateTime.Now - _ultimoErrorRegistrado >= BO_Backup.IntervaloBackupAutomatico)
                {
                    _ultimoErrorRegistrado = DateTime.Now;
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Backup",
                        "Fallo el backup programado (cada 24 h), se reintenta cada hora: " + ex.Message,
                        SeveridadBitacora.Error);
                }
                return null;
            }
            finally
            {
                Interlocked.Exchange(ref _enCurso, 0);
            }
        }
    }
}
