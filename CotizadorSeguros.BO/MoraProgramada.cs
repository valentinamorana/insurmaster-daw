using System;
using System.Diagnostics;
using System.Threading;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Reloj del control de mora (M-04), como el de BackupProgramado: arranca con la
    // aplicacion, se fija cada hora y corre el control una vez por dia. Un reinicio, u otro
    // proceso con su propio reloj, puede repetirlo el mismo dia: no suspende dos veces (ver
    // BO_Cuota.ControlarMora).
    public static class MoraProgramada
    {
        public static readonly TimeSpan Revision = TimeSpan.FromHours(1);
        private static readonly TimeSpan PrimeraRevision = TimeSpan.FromMinutes(2);

        private static Timer _reloj;
        private static int _enCurso;
        private static DateTime _ultimoDia = DateTime.MinValue;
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

        // Devuelve cuantas polizas suspendio, o null si hoy ya habia corrido o no se pudo.
        public static int? Revisar()
        {
            if (Interlocked.CompareExchange(ref _enCurso, 1, 0) != 0) return null;
            try
            {
                var hoy = BO_Cuota.Hoy();
                if (_ultimoDia == hoy) return null;
                // Con la integridad comprometida la aplicacion esta en mantenimiento: no se
                // suspende a nadie con datos que pueden estar adulterados.
                VerificadorIntegridad.VerificarSiVencida();
                if (VerificadorIntegridad.Comprometido)
                {
                    Trace.TraceWarning("[MoraProgramada] integridad comprometida: se omite el control.");
                    return null;
                }
                var suspendidas = new BO_Cuota().ControlarMora();
                _ultimoDia = hoy;
                return suspendidas;
            }
            catch (Exception ex)
            {
                Trace.TraceError("[MoraProgramada] " + ex);
                // Se reintenta en la proxima revision; a la bitacora va una vez por dia.
                if (_ultimoErrorRegistrado != DateTime.Today)
                {
                    _ultimoErrorRegistrado = DateTime.Today;
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Cuotas",
                        "Falló el control diario de mora, se reintenta cada hora.", SeveridadBitacora.Error);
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
