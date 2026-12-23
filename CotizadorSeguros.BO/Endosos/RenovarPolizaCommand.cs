using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class RenovarPolizaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly int _meses;
        private DateTime _fechaFinAnterior;
        private EstadoPoliza _estadoAnterior;
        private int _ultimaCuotaAnterior;
        private string _estadoPagoAnterior;

        public TipoEndoso TipoEndoso => TipoEndoso.Renovar;
        public string Descripcion => Textos.T("ENDOSO_DESC_RENOVAR", _meses);
        public int? EndosoId { get; private set; }
        public int Meses => _meses;

        // Tope de cobertura contratada hacia adelante. Sin esto la renovacion se
        // podia repetir sin limite y una poliza recien emitida quedaba con anios de
        // vigencia acumulada.
        public const int MesesMaximosPorDelante = 24;

        public RenovarPolizaCommand(int meses)
        {
            if (meses <= 0 || meses > 24) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_RENOVAR_MESES"));
            _meses = meses;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_RENOVAR_CANCELADA"));
            if (p.Estado == EstadoPoliza.Suspendida)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_SUSPENDIDA"));

            // Una poliza ya vencida se renueva desde hoy, no desde su vencimiento
            // (si no, la renovacion podia nacer vencida).
            var desde = p.FechaFin < DateTime.Today ? DateTime.Today : p.FechaFin;
            var nuevaFechaFin = desde.AddMonths(_meses);
            if (nuevaFechaFin > DateTime.Today.AddMonths(MesesMaximosPorDelante))
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_RENOVAR_TOPE", MesesMaximosPorDelante, Textos.Fecha(p.FechaFin)));

            // Una poliza vencida libera a su titular y sus vehiculos: renovarla despues
            // podia dejar un vehiculo asegurado dos veces o una poliza sin titular activo.
            BO_Poliza.ValidarTitularYVehiculos(p);

            _fechaFinAnterior = p.FechaFin;
            _estadoAnterior = p.Estado;

            p.FechaFin = nuevaFechaFin;
            p.Estado = EstadoPoliza.Renovada;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.Renovar,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                DatosAnteriores = $"FechaFin={_fechaFinAnterior:yyyy-MM-dd};Estado={_estadoAnterior}",
                DatosNuevos = $"FechaFin={p.FechaFin:yyyy-MM-dd};Estado=Renovada"
            });

            // Cuotas del periodo que se agrega (M-04), despues de las que ya tenia.
            _ultimaCuotaAnterior = new DAL_Cuota().UltimoNumero(p.Id);
            new BO_Cuota().Generar(p, desde, _meses);

            // Con cuotas nuevas sin pagar, una poliza PAGADA deja de estarlo (A-19).
            _estadoPagoAnterior = p.EstadoPago;
            var estadoPago = new BO_Cuota().EstadoPagoSegunCuotas(p.Id);
            if (estadoPago != null && estadoPago != p.EstadoPago)
            {
                p.EstadoPago = estadoPago;
                _dalPoliza.Actualizar(p);
            }
        }

        public void Deshacer(Poliza p)
        {
            if (!new DAL_Cuota().EliminarPosteriores(p.Id, _ultimaCuotaAnterior))
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_DESHACER_CUOTA_PAGADA"));
            p.FechaFin = _fechaFinAnterior;
            p.Estado = _estadoAnterior;
            if (_estadoPagoAnterior != null) p.EstadoPago = _estadoPagoAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
