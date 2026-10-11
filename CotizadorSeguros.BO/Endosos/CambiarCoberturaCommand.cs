using System;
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
            if (_nuevaCoberturaId == p.TipoCoberturaId)
                throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_MISMA_COBERTURA"));

            var nuevaCob = _dalTC.ObtenerPorId(_nuevaCoberturaId);
            if (nuevaCob == null) throw new ExcepcionEndoso(Textos.T("ERR_ENDOSO_COBERTURA_NO_ENCONTRADA"));

            _coberturaIdAnterior = p.TipoCoberturaId;
            _primaAnterior = p.Prima;

            p.TipoCoberturaId = _nuevaCoberturaId;
            p.TipoCobertura = nuevaCob;
            p.Prima = RecalcularPrima(p, nuevaCob);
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
            p.TipoCoberturaId = _coberturaIdAnterior;
            p.TipoCobertura = _dalTC.ObtenerPorId(_coberturaIdAnterior);
            p.Prima = _primaAnterior;
            Auditoria.AsignarModificacion(p);
            _dalPoliza.Actualizar(p);
            if (EndosoId.HasValue) _dalEndoso.MarcarRevertido(EndosoId.Value);
        }

        private static decimal RecalcularPrima(Poliza p, TipoCobertura nuevaCob)
        {
            // Suma de primas-base por vehiculo activo + porcentaje de la nueva cobertura
            decimal baseTotal = 0m;
            if (p.Vehiculos != null)
            {
                foreach (var pv in p.Vehiculos)
                    if (!pv.FechaBaja.HasValue) baseTotal += pv.PrimaVehiculo;
            }
            var ajuste = 1m + (nuevaCob.PorcentajePrima / 100m);
            return Math.Round(baseTotal * ajuste, 2);
        }
    }
}
