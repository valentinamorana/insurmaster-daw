using System;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class AltaVehiculoFlotaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_Vehiculo _dalVeh = new DAL_Vehiculo();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly int _vehiculoId;
        private readonly decimal _primaVehiculo;
        private int _polizaVehiculoIdCreado;
        private decimal _primaAnteriorPoliza;

        public TipoEndoso TipoEndoso => TipoEndoso.AltaVehiculo;
        public string Descripcion => $"Alta de vehiculo #{_vehiculoId} en flota";
        public int? EndosoId { get; private set; }

        public AltaVehiculoFlotaCommand(int vehiculoId, decimal primaVehiculo)
        {
            _vehiculoId = vehiculoId;
            _primaVehiculo = primaVehiculo;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza("No se puede modificar una poliza cancelada.");

            var veh = _dalVeh.ObtenerPorId(_vehiculoId);
            if (veh == null || !veh.Activo) throw new ExcepcionEndoso("Vehiculo no encontrado o inactivo.");
            if (veh.ClienteId != p.ClienteId) throw new ExcepcionEndoso("El vehiculo no pertenece al cliente de la poliza.");

            _primaAnteriorPoliza = p.Prima;

            var pv = new PolizaVehiculo
            {
                PolizaId = p.Id,
                VehiculoId = _vehiculoId,
                PrimaVehiculo = _primaVehiculo
            };
            _dalPoliza.InsertarVehiculo(pv);
            _polizaVehiculoIdCreado = pv.Id;

            p.Prima = p.Prima + _primaVehiculo;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.AltaVehiculo,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                DatosAnteriores = $"Prima={_primaAnteriorPoliza:F2}",
                DatosNuevos = $"VehiculoId={_vehiculoId};PrimaAgregada={_primaVehiculo:F2};PrimaTotal={p.Prima:F2};PolizaVehiculoId={pv.Id}"
            });
        }

        public void Deshacer(Poliza p)
        {
            // No borramos fisicamente: damos de baja con motivo "reversion"
            if (_polizaVehiculoIdCreado > 0)
                _dalPoliza.DarBajaVehiculo(_polizaVehiculoIdCreado, "Reversion de endoso de alta");
            p.Prima = _primaAnteriorPoliza;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
