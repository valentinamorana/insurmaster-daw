using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Cuotas y mora (M-04).
    //  - Al emitir (y al renovar, por el periodo que se agrega) se generan segun la forma de
    //    pago. La suma da exacta la prima del periodo: el redondeo va en la ultima.
    //  - Una cuota con mas de MORA_DIAS dias de vencida suspende la poliza con el endoso
    //    Suspender, motivo "Mora". Al pagar todas las vencidas se reactiva con el endoso
    //    Activar. Una suspension por otro motivo no se toca.
    //  - Las polizas emitidas antes de esta mejora no tienen cuotas ni entran en el control.
    public class BO_Cuota
    {
        public const string PatenteRegistrarPago = CodigoPatente.RegistrarPago;
        public const string ClaveDiasMora = "MORA_DIAS";
        public const int DiasMoraPorDefecto = 30;
        public const int DiasMoraMinimo = 1;
        public const int DiasMoraMaximo = 365;
        // Motivo guardado en el endoso. Fijo en todos los idiomas: por el se reconoce la
        // suspension al pagar (en pantalla se traduce, ENDOSO_MOTIVO_MORA).
        public const string MotivoMora = "Mora";
        private const string Modulo = "Cuotas";

        private readonly DAL_Cuota _dal = new DAL_Cuota();

        internal static Func<DateTime> Hoy = () => DateTime.Today;

        // ---- Plan de cuotas ----

        // Meses que cubre cada cuota; 0 = una sola.
        private static int MesesPorCuota(string formaPago)
        {
            switch ((formaPago ?? "").ToUpperInvariant())
            {
                case "MENSUAL": return 1;
                case "TRIMESTRAL": return 3;
                case "SEMESTRAL": return 6;
                case "ANUAL": return 12;
                default: return 0;
            }
        }

        // Se paga por adelantado: la primera vence el dia que empieza el periodo.
        public static List<Cuota> Plan(decimal total, string formaPago, DateTime desde, int meses, int ultimoNumero = 0)
        {
            var cada = MesesPorCuota(formaPago);
            var n = cada == 0 ? 1 : Math.Max(1, (meses + cada - 1) / cada);
            var importe = Math.Floor(total * 100m / n) / 100m;
            return Enumerable.Range(0, n).Select(i => new Cuota
            {
                Numero = ultimoNumero + i + 1,
                FechaVencimiento = desde.Date.AddMonths(i * cada),
                Importe = i == n - 1 ? total - importe * (n - 1) : importe,
                Estado = EstadoCuota.Pendiente
            }).ToList();
        }

        // Dentro de la transaccion de la emision o de la renovacion.
        internal void Generar(Poliza p, DateTime desde, int meses) =>
            _dal.Alta(p.Id, Plan(BO_Poliza.PrimaDelPeriodo(p.Prima, meses), p.FormaPago, desde, meses, _dal.UltimoNumero(p.Id)));

        // ---- Consulta ----

        public List<Cuota> ListarPorPoliza(int polizaId)
        {
            ExigirVer();
            return _dal.ListarPorPoliza(polizaId);
        }

        public List<Cuota> ListarVencidas()
        {
            BO_Usuario.ExigirPatente(PatenteRegistrarPago);
            return _dal.ListarVencidas(Hoy());
        }

        public Cuota ObtenerParaPagar(int id)
        {
            BO_Usuario.ExigirPatente(PatenteRegistrarPago);
            var c = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_NO_EXISTE"));
            ExigirPagable(c);
            return c;
        }

        // Quien ve la poliza ve sus cuotas (mismo criterio que PolizaDetalle).
        private static void ExigirVer()
        {
            if (!BO_Usuario.ActorTienePatente(PatenteRegistrarPago) && !BO_Usuario.ActorTienePatente(CodigoPatente.EmitirPoliza))
                BO_Usuario.ExigirPatente(CodigoPatente.EndosarPoliza);
        }

        private static void ExigirPagable(Cuota c)
        {
            if (c.Estado == EstadoCuota.Pagada) throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_PAGADA"));
            if (!c.EsExigible) throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_POLIZA_CANCELADA"));
        }

        // ---- Pago ----

        // Devuelve true si con este pago la poliza se reactivo.
        public bool RegistrarPago(int id, MedioPago medio)
        {
            BO_Usuario.ExigirPatente(PatenteRegistrarPago);
            return RegistrarPagoSinControlDePermiso(id, medio);
        }

        // Sin control de permiso: solo para la semilla y los datos de demo.
        internal bool RegistrarPagoSinControlDePermiso(int id, MedioPago medio)
        {
            if (!Enum.IsDefined(typeof(MedioPago), medio)) throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_MEDIO"));
            Cuota c;
            Poliza reactivada = null;
            var boPoliza = new BO_Poliza();
            using (var uow = new UnidadDeTrabajo())
            {
                // El lock de Poliza serializa el pago con los endosos y con el control de mora.
                VerificadorIntegridad.BloquearParaEscritura(VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
                c = _dal.ObtenerPorId(id) ?? throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_NO_EXISTE"));
                ExigirPagable(c);
                var a = DateTime.Now;
                // Sin fracciones: DATETIME redondea a 1/300 s.
                if (!_dal.Pagar(id, medio, new DateTime(a.Year, a.Month, a.Day, a.Hour, a.Minute, a.Second)))
                    throw new ExcepcionNegocio(Textos.T("ERR_CUOTA_PAGADA"));
                if (_dal.ContarVencidas(c.PolizaId, Hoy()) == 0) reactivada = boPoliza.ReactivarPorPago(c.PolizaId);
                boPoliza.ActualizarEstadoPago(c.PolizaId, EstadoPagoSegunCuotas(c.PolizaId));
                uow.Confirmar();
            }
            BO_Bitacora.LogModificacion(Modulo, $"Pago de la cuota {c.Numero}/{c.TotalCuotas} de la póliza {c.NumeroPoliza}: {Formato.Moneda(c.Importe)} ({medio})");
            if (reactivada != null)
                BO_Bitacora.LogEndoso("ActivarPolizaCommand", c.PolizaId, $"póliza={c.NumeroPoliza} reactivada: no quedan cuotas vencidas");
            return reactivada != null;
        }

        // ---- Estado de pago de la poliza (A-19) ----

        // Lo que corresponde a Poliza.EstadoPago segun sus cuotas. Null si la poliza no
        // tiene cuotas (es anterior a M-04): de esas no se sabe que se pago.
        internal string EstadoPagoSegunCuotas(int polizaId)
        {
            var cuotas = _dal.ListarPorPoliza(polizaId);
            if (cuotas.Count == 0) return null;
            if (cuotas.All(c => c.Estado == EstadoCuota.Pagada)) return EstadoPagoPoliza.Pagada;
            if (EstaEnMora(polizaId)) return EstadoPagoPoliza.EnMora;
            return cuotas.Any(c => c.Estado == EstadoCuota.Pagada) ? EstadoPagoPoliza.AlDia : EstadoPagoPoliza.Pendiente;
        }

        // Una sola vez por base (marca en Configuracion): antes de A-19 EstadoPago quedaba
        // siempre en PENDIENTE aunque se pagaran las cuotas. Se corrige con el lock de
        // Poliza tomado y solo en las polizas cuya fila coincide con su DVH: re-sellar una
        // alterada seria tapar la alteracion (esa la sigue informando la verificacion).
        // Devuelve cuantas polizas cambio; -1 si la base ya estaba sincronizada.
        public const string ClaveEstadoPagoSincronizado = "EstadoPagoSincronizado";

        internal int SincronizarEstadoPago(out List<int> alteradas)
        {
            alteradas = new List<int>();
            var dalConfig = new DAL_Configuracion();
            if (dalConfig.Obtener(ClaveEstadoPagoSincronizado) == "1") return -1;

            var cambiadas = 0;
            var saltadas = alteradas;
            using (ContextoUsuario.ComoSistema())
                VerificadorIntegridad.EscribirProtegido(() =>
                {
                    var dalPoliza = new DAL_Poliza();
                    var boPoliza = new BO_Poliza();
                    foreach (var p in dalPoliza.Listar(incluirRelaciones: false, incluirInactivas: true))
                    {
                        var estado = EstadoPagoSegunCuotas(p.Id);
                        if (estado == null || estado == p.EstadoPago) continue;
                        if (p.DVH != VerificadorIntegridad.CalcularDVH(p)) { saltadas.Add(p.Id); continue; }
                        boPoliza.ActualizarEstadoPago(p.Id, estado);
                        cambiadas++;
                    }
                    dalConfig.Guardar(ClaveEstadoPagoSincronizado, "1", null);
                }, VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
            return cambiadas;
        }

        // ---- Mora ----

        // Vencida desde hace MAS de N dias = vencida antes de esta fecha.
        internal static DateTime LimiteDeMora() => Hoy().AddDays(-BO_Configuracion.Entero(ClaveDiasMora));

        internal bool EstaEnMora(int polizaId) => _dal.TieneVencidasAntesDe(polizaId, LimiteDeMora());

        // Control diario (MoraProgramada). Repetirlo no hace nada: una poliza ya suspendida
        // no se elige, y el estado se vuelve a mirar con el lock tomado. Devuelve cuantas suspendio.
        public int ControlarMora()
        {
            using (ContextoUsuario.ComoSistema())
            {
                _dal.MarcarVencidas(Hoy());
                var suspendidas = 0;
                foreach (var id in _dal.PolizasParaSuspender(Hoy(), LimiteDeMora()))
                {
                    try { if (Suspender(id)) suspendidas++; }
                    catch (ExcepcionNegocio ex) { Trace.TraceWarning("[Mora] poliza #" + id + ": " + ex.Message); }
                    catch (ExcepcionEstadoPoliza ex) { Trace.TraceWarning("[Mora] poliza #" + id + ": " + ex.Message); }
                }
                return suspendidas;
            }
        }

        // Al abrir el detalle de una poliza. Lo hace el sistema, no quien la mira.
        public bool ControlarMora(int polizaId)
        {
            using (ContextoUsuario.ComoSistema())
            {
                _dal.MarcarVencidas(Hoy(), polizaId);
                return EstaEnMora(polizaId) && Suspender(polizaId);
            }
        }

        private static bool Suspender(int polizaId)
        {
            var p = new BO_Poliza().SuspenderPorMora(polizaId);
            if (p == null) return false;
            BO_Bitacora.Log(TipoEventoBitacora.Endoso, Modulo, $"Póliza {p.NumeroPoliza} suspendida por mora", SeveridadBitacora.Warning);
            return true;
        }

        // Una fila por poliza con cuotas vencidas, primero la de mayor atraso (reporte de mora).
        internal static List<PolizaEnMora> AgruparPorPoliza(IEnumerable<Cuota> vencidas, DateTime hoy) =>
            vencidas.GroupBy(c => c.PolizaId).Select(g => new PolizaEnMora
            {
                Id = g.Key,
                NumeroPoliza = g.First().NumeroPoliza,
                Cliente = g.First().NombreCliente,
                Estado = g.First().EstadoPoliza,
                Cuotas = g.Count(),
                Importe = g.Sum(c => c.Importe),
                Dias = g.Max(c => c.DiasDeAtraso(hoy))
            }).OrderByDescending(p => p.Dias).ThenBy(p => p.NumeroPoliza, StringComparer.Ordinal).ToList();
    }
}
