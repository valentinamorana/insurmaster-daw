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
        private readonly DAL_Vehiculo _dalVeh = new DAL_Vehiculo();
        private readonly int _polizaVehiculoId;
        private readonly string _motivo;
        private decimal _primaAnteriorPoliza;
        private decimal _primaVehiculoBajada;

        public TipoEndoso TipoEndoso => TipoEndoso.BajaVehiculo;
        public string Descripcion => Textos.T("ENDOSO_DESC_BAJA_VEHICULO", _polizaVehiculoId);
        public int? EndosoId { get; private set; }

        public BajaVehiculoFlotaCommand(int polizaVehiculoId, string motivo)
        {
            _polizaVehiculoId = polizaVehiculoId;
            _motivo = motivo;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_CANCELADA"));
            if (p.Estado == EstadoPoliza.Suspendida)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_SUSPENDIDA"));

            var pv = p.Vehiculos.FirstOrDefault(x => x.Id == _polizaVehiculoId);
            if (pv == null) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_NO_EN_POLIZA"));
            if (pv.FechaBaja.HasValue) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_YA_BAJA"));
            if (p.Vehiculos.Count(x => !x.FechaBaja.HasValue) <= 1)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_UNICO_VEHICULO"));

            _primaAnteriorPoliza = p.Prima;
            _primaVehiculoBajada = ParteDeLaPrima(p, pv);

            _dalPoliza.DarBajaVehiculo(_polizaVehiculoId, _motivo);
            pv.FechaBaja = DateTime.Now;
            pv.MotivoBaja = _motivo;

            p.Prima = Math.Max(0m, p.Prima - _primaVehiculoBajada);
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

        // Lo que el vehiculo aporta a la prima de la poliza: su parte proporcional
        // (PrimaVehiculo sobre la suma de la flota activa) de la prima vigente.
        // Desde que PrimaVehiculo es la prima neta (PolizaBuilder.ConVehiculosDe) la
        // suma de la flota cierra con Poliza.Prima y esto da exactamente PrimaVehiculo.
        // Las polizas emitidas antes guardan la prima SIN descuentos: restarla tal
        // cual les sacaba de mas (una flota con 50% de descuento quedaba en 0); con la
        // proporcion se resta la parte que de verdad paga el vehiculo.
        private static decimal ParteDeLaPrima(Poliza p, PolizaVehiculo pv)
        {
            var sumaFlota = p.Vehiculos.Where(x => !x.FechaBaja.HasValue).Sum(x => x.PrimaVehiculo);
            if (sumaFlota <= 0m) return 0m;
            if (sumaFlota == p.Prima) return pv.PrimaVehiculo;
            return Math.Round(p.Prima * pv.PrimaVehiculo / sumaFlota, 2);
        }

        public void Deshacer(Poliza p)
        {
            var pv = p.Vehiculos?.FirstOrDefault(x => x.Id == _polizaVehiculoId);
            if (pv == null) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_NO_EN_POLIZA"));

            // Mientras estuvo fuera de la flota el vehiculo pudo darse de baja o
            // entrar en otra poliza: volverlo a esta lo dejaria asegurado dos veces
            // (mismos controles que el alta de vehiculo).
            var veh = _dalVeh.ObtenerPorId(pv.VehiculoId);
            if (veh == null || !veh.Activo) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO"));
            if (veh.ClienteId != p.ClienteId) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_VEHICULO_AJENO"));
            var otraPoliza = _dalPoliza.PolizaVigenteConVehiculo(pv.VehiculoId, p.Id);
            if (otraPoliza != null) throw new ExcepcionEndoso(Textos.T("ERR_VEHICULO_YA_ASEGURADO", otraPoliza));

            _dalPoliza.RestaurarVehiculo(_polizaVehiculoId);
            pv.FechaBaja = null; pv.MotivoBaja = null;

            // Valor absoluto anterior y no "prima + parte del vehiculo": BO_Poliza solo
            // deja deshacer el ULTIMO endoso de la poliza (no hay endosos posteriores
            // cuya prima se pueda pisar), y sumar la parte no devolvia el valor
            // original cuando Ejecutar la habia recortado con Math.Max(0, ...).
            p.Prima = _primaAnteriorPoliza;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }
    }
}
