using System;
using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Builders
{
    public class PolizaBuilder
    {
        private Poliza _p = new Poliza();
        private static readonly Random _rand = new Random();

        public PolizaBuilder DesdeCotizacion(Cotizacion c)
        {
            _p.CotizacionId = c.Id;
            _p.ClienteId = c.ClienteId;
            _p.ProductoId = c.ProductoId;
            _p.TipoCoberturaId = c.TipoCoberturaId;
            _p.Prima = c.PrimaFinal;
            _p.FechaInicio = DateTime.Today;
            _p.FechaFin = DateTime.Today.AddMonths(c.VigenciaMeses);
            return this;
        }

        public PolizaBuilder ConVehiculosDe(Cotizacion c)
        {
            _p.Vehiculos = new List<PolizaVehiculo>();
            foreach (var cv in c.Vehiculos)
                _p.Vehiculos.Add(new PolizaVehiculo
                {
                    VehiculoId = cv.VehiculoId,
                    PrimaVehiculo = cv.PrimaVehiculo
                });
            return this;
        }

        public PolizaBuilder ConFormaPago(string formaPago)
        {
            _p.FormaPago = formaPago;
            return this;
        }

        public PolizaBuilder ConEstadoPago(string estadoPago)
        {
            _p.EstadoPago = estadoPago;
            return this;
        }

        public Poliza Build()
        {
            if (string.IsNullOrEmpty(_p.NumeroPoliza))
                _p.NumeroPoliza = "POL-" + DateTime.Now.ToString("yyyyMMddHHmmss") + "-" + _rand.Next(100, 999);
            _p.Estado = EstadoPoliza.Vigente;
            _p.FechaActivacion = DateTime.Now;
            Auditoria.AsignarCreacion(_p);
            var resultado = _p;
            _p = new Poliza();
            return resultado;
        }
    }
}
