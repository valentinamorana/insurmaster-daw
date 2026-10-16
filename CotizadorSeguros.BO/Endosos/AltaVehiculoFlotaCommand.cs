using System;
using System.Linq;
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
        public string Descripcion => Textos.T("ENDOSO_DESC_ALTA_VEHICULO", _vehiculoId);
        public int? EndosoId { get; private set; }

        public AltaVehiculoFlotaCommand(int vehiculoId, decimal primaVehiculo)
        {
            _vehiculoId = vehiculoId;
            _primaVehiculo = primaVehiculo;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_CANCELADA"));

            var veh = _dalVeh.ObtenerPorId(_vehiculoId);
            if (veh == null || !veh.Activo) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO"));
            if (veh.ClienteId != p.ClienteId) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_AJENO"));

            // Puede existir una fila previa (el vehiculo ya estuvo en la flota). El unique
            // UQ_PolizaVehiculo (PolizaId, VehiculoId) abarca tambien las filas dadas de baja,
            // asi que reinsertar choca: si la fila existe la reactivamos en vez de insertar.
            var existente = p.Vehiculos?.FirstOrDefault(x => x.VehiculoId == _vehiculoId);
            if (existente != null && !existente.FechaBaja.HasValue)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_EN_FLOTA"));

            // Un vehiculo no puede tener cobertura vigente en dos polizas a la vez.
            var otraPoliza = _dalPoliza.PolizaVigenteConVehiculo(_vehiculoId, p.Id);
            if (otraPoliza != null)
                throw new ExcepcionEndoso(Textos.T("ERR_VEHICULO_YA_ASEGURADO", otraPoliza));

            _primaAnteriorPoliza = p.Prima;

            if (existente != null)
            {
                _dalPoliza.ReactivarVehiculo(existente.Id, _primaVehiculo);
                existente.FechaBaja = null;
                existente.MotivoBaja = null;
                existente.PrimaVehiculo = _primaVehiculo;
                _polizaVehiculoIdCreado = existente.Id;
            }
            else
            {
                var pv = new PolizaVehiculo
                {
                    PolizaId = p.Id,
                    VehiculoId = _vehiculoId,
                    PrimaVehiculo = _primaVehiculo
                };
                _dalPoliza.InsertarVehiculo(pv);
                _polizaVehiculoIdCreado = pv.Id;
                p.Vehiculos?.Add(pv);
            }

            // _primaVehiculo es la prima NETA (con la proporcion de descuento de la
            // cotizacion, ver BO_Poliza.CalcularPrimaAltaVehiculo): la misma que se
            // guarda en PolizaVehiculo y que despues resta la baja.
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
                DatosNuevos = $"VehiculoId={_vehiculoId};PrimaAgregada={_primaVehiculo:F2};PrimaTotal={p.Prima:F2};PolizaVehiculoId={_polizaVehiculoIdCreado}"
            });
        }

        public void Deshacer(Poliza p)
        {
            // No borramos fisicamente: damos de baja con motivo "reversion"
            if (_polizaVehiculoIdCreado > 0)
                _dalPoliza.DarBajaVehiculo(_polizaVehiculoIdCreado, Textos.T("ENDOSO_MOTIVO_REVERSION_ALTA"));
            p.Prima = _primaAnteriorPoliza;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
