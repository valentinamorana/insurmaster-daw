using System;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class BajaVehiculoFlotaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly int _polizaVehiculoId;
        private readonly string _motivo;
        private decimal _primaAnteriorPoliza;
        private decimal _primaVehiculoBajada;

        public TipoEndoso TipoEndoso => TipoEndoso.BajaVehiculo;
        public string Descripcion => $"Baja de vehiculo #{_polizaVehiculoId} en flota";
        public int? EndosoId { get; private set; }

        public BajaVehiculoFlotaCommand(int polizaVehiculoId, string motivo)
        {
            _polizaVehiculoId = polizaVehiculoId;
            _motivo = motivo;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza("No se puede modificar una poliza cancelada.");

            var pv = p.Vehiculos.FirstOrDefault(x => x.Id == _polizaVehiculoId);
            if (pv == null) throw new ExcepcionEndoso("PolizaVehiculo no encontrado en esta poliza.");
            if (pv.FechaBaja.HasValue) throw new ExcepcionEndoso("El vehiculo ya esta dado de baja.");
            if (p.Vehiculos.Count(x => !x.FechaBaja.HasValue) <= 1)
                throw new ExcepcionEndoso("No se puede dar de baja al unico vehiculo activo de la poliza. Cancele la poliza si corresponde.");

            _primaAnteriorPoliza = p.Prima;
            _primaVehiculoBajada = pv.PrimaVehiculo;

            _dalPoliza.DarBajaVehiculo(_polizaVehiculoId, _motivo);
            pv.FechaBaja = DateTime.Now;
            pv.MotivoBaja = _motivo;

            p.Prima = Math.Max(0m, p.Prima - pv.PrimaVehiculo);
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.BajaVehiculo,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                Motivo = _motivo,
                DatosAnteriores = $"Prima={_primaAnteriorPoliza:F2};PolizaVehiculoId={_polizaVehiculoId};PrimaVehiculo={_primaVehiculoBajada:F2}",
                DatosNuevos = $"Prima={p.Prima:F2}"
            });
        }

        public void Deshacer(Poliza p)
        {
            _dalPoliza.RestaurarVehiculo(_polizaVehiculoId);
            var pv = p.Vehiculos.FirstOrDefault(x => x.Id == _polizaVehiculoId);
            if (pv != null) { pv.FechaBaja = null; pv.MotivoBaja = null; }

            p.Prima = _primaAnteriorPoliza;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
