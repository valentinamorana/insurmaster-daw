using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Endosos
{
    public class CambiarCoberturaCommand : IPolizaCommand
    {
        private readonly DAL_Poliza _dalPoliza = new DAL_Poliza();
        private readonly DAL_TipoCobertura _dalTC = new DAL_TipoCobertura();
        private readonly DAL_EndosoPoliza _dalEndoso = new DAL_EndosoPoliza();
        private readonly int _nuevaCoberturaId;
        private int _coberturaIdAnterior;
        private decimal _primaAnterior;
        private decimal _factor;
        // Prima de cada vehiculo activo antes del cambio (PolizaVehiculo.Id -> prima).
        // Deshacer las restaura tal cual: dividir por el factor no vuelve al valor
        // original, porque cada multiplicacion ya se redondeo a 2 decimales.
        private Dictionary<int, decimal> _primasVehiculosAnteriores = new Dictionary<int, decimal>();

        public TipoEndoso TipoEndoso => TipoEndoso.CambiarCobertura;
        public string Descripcion => Textos.T("ENDOSO_DESC_CAMBIAR_COBERTURA", _nuevaCoberturaId);
        public int? EndosoId { get; private set; }

        public CambiarCoberturaCommand(int nuevaCoberturaId)
        {
            if (nuevaCoberturaId <= 0) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_COBERTURA_INVALIDA"));
            _nuevaCoberturaId = nuevaCoberturaId;
        }

        public void Ejecutar(Poliza p)
        {
            if (p.Estado == EstadoPoliza.Cancelada || p.Estado == EstadoPoliza.Anulada)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_CANCELADA_ANULADA"));
            if (p.Estado == EstadoPoliza.Suspendida)
                throw new ExcepcionEstadoPoliza(Textos.T("ERR_ENDOSO_POLIZA_SUSPENDIDA"));
            if (_nuevaCoberturaId == p.TipoCoberturaId)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_MISMA_COBERTURA"));

            var nuevaCob = _dalTC.ObtenerPorId(_nuevaCoberturaId);
            // Una cobertura dada de baja ya no se vende: tampoco se puede pasar a ella
            // por endoso (la cotizacion ya exige que este activa).
            if (nuevaCob == null || !nuevaCob.Activo) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_COBERTURA_NO_ENCONTRADA"));

            var coberturaAnterior = p.TipoCobertura != null && p.TipoCobertura.Id == p.TipoCoberturaId
                ? p.TipoCobertura
                : _dalTC.ObtenerPorId(p.TipoCoberturaId);

            _coberturaIdAnterior = p.TipoCoberturaId;
            _primaAnterior = p.Prima;
            _factor = FactorDeCambio(coberturaAnterior, nuevaCob);
            _primasVehiculosAnteriores = (p.Vehiculos ?? new List<PolizaVehiculo>())
                .Where(pv => !pv.FechaBaja.HasValue)
                .ToDictionary(pv => pv.Id, pv => pv.PrimaVehiculo);

            p.TipoCoberturaId = _nuevaCoberturaId;
            p.TipoCobertura = nuevaCob;
            p.Prima = Math.Round(p.Prima * _factor, 2);
            EscalarVehiculos(p, _factor);
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);

            EndosoId = _dalEndoso.Alta(new EndosoPoliza
            {
                PolizaId = p.Id,
                TipoEndoso = TipoEndoso.CambiarCobertura,
                FechaEndoso = DateTime.Now,
                EmitidoPor = Auditoria.UsuarioActual(),
                DatosAnteriores = $"CoberturaId={_coberturaIdAnterior};Prima={_primaAnterior:F2}",
                DatosNuevos = $"CoberturaId={_nuevaCoberturaId};Prima={p.Prima:F2}"
            });
        }

        public void Deshacer(Poliza p)
        {
            // Se vuelve a la cobertura anterior aunque hoy este dada de baja: deshacer
            // no "vende" una cobertura nueva, restaura el estado que la poliza ya tenia.
            p.TipoCoberturaId = _coberturaIdAnterior;
            p.TipoCobertura = _dalTC.ObtenerPorId(_coberturaIdAnterior);
            p.Prima = _primaAnterior;
            foreach (var par in _primasVehiculosAnteriores)
            {
                _dalPoliza.RestaurarFilaVehiculo(par.Key, null, null, par.Value);
                var pv = p.Vehiculos?.FirstOrDefault(x => x.Id == par.Key);
                if (pv != null) pv.PrimaVehiculo = par.Value;
            }
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }

        // La prima vigente YA incluye el recargo de la cobertura actual (y los
        // descuentos de la cotizacion). Antes se aplicaba el recargo nuevo encima,
        // sin sacar el anterior: Plata (+15%) -> Oro (+25%) -> Plata no volvia al
        // valor original, y pasar a una cobertura de +0% no bajaba nada. El cambio
        // es proporcional: se quita el recargo viejo y se aplica el nuevo.
        private static decimal FactorDeCambio(TipoCobertura anterior, TipoCobertura nueva)
        {
            var recargoAnterior = 1m + ((anterior?.PorcentajePrima ?? 0m) / 100m);
            var recargoNuevo = 1m + (nueva.PorcentajePrima / 100m);
            if (recargoAnterior <= 0m) return recargoNuevo;
            return recargoNuevo / recargoAnterior;
        }

        private void EscalarVehiculos(Poliza p, decimal factor)
        {
            _dalPoliza.EscalarPrimasVehiculos(p.Id, factor);
            if (p.Vehiculos == null) return;
            foreach (var pv in p.Vehiculos)
                if (!pv.FechaBaja.HasValue) pv.PrimaVehiculo = Math.Round(pv.PrimaVehiculo * factor, 2);
        }
    }
}
