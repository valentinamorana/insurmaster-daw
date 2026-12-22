using System;
using System.Collections.Generic;
using System.Linq;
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

        // Cada PolizaVehiculo guarda su prima NETA: la de la cotizacion (sin descuentos)
        // con el descuento total prorrateado. Antes guardaba la prima sin descuentos
        // mientras Poliza.Prima es la final con descuentos, y la baja de un vehiculo
        // restaba de mas: una flota con 50% de descuento podia quedar en prima 0.
        // Con la neta, la suma de la flota cierra contra Poliza.Prima y alta/baja
        // suman/restan lo que ese vehiculo efectivamente paga.
        public PolizaBuilder ConVehiculosDe(Cotizacion c)
        {
            _p.Vehiculos = new List<PolizaVehiculo>();
            var factor = FactorNeto(c);
            foreach (var cv in c.Vehiculos)
                _p.Vehiculos.Add(new PolizaVehiculo
                {
                    VehiculoId = cv.VehiculoId,
                    PrimaVehiculo = Math.Round(cv.PrimaVehiculo * factor, 2)
                });

            // El redondeo por vehiculo puede dejar unos centavos de diferencia con la
            // prima final: se le ajustan al de mayor prima para que la suma cierre exacta.
            if (_p.Vehiculos.Count > 0)
            {
                var diferencia = c.PrimaFinal - _p.Vehiculos.Sum(pv => pv.PrimaVehiculo);
                if (diferencia != 0m)
                {
                    var mayor = _p.Vehiculos.OrderByDescending(pv => pv.PrimaVehiculo).First();
                    mayor.PrimaVehiculo = Math.Max(0m, mayor.PrimaVehiculo + diferencia);
                }
            }
            return this;
        }

        // Proporcion de la prima que queda despues de los descuentos de la cotizacion
        // (PrimaFinal / prima sin descuentos). 1 si no hubo descuentos. La usa tambien
        // el endoso de alta de vehiculo, para que el vehiculo que se suma a la flota
        // lleve el mismo descuento que el resto.
        internal static decimal FactorNeto(Cotizacion c)
        {
            if (c == null) return 1m;
            var sinDescuentos = c.PrimaFinal + c.MontoDescuentos;
            if (sinDescuentos <= 0m || c.MontoDescuentos <= 0m) return 1m;
            return c.PrimaFinal / sinDescuentos;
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
                _p.NumeroPoliza = "POL-" + DateTime.Now.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" + _rand.Next(100, 999);
            _p.Estado = EstadoPoliza.Vigente;
            _p.FechaActivacion = DateTime.Now;
            Auditoria.AsignarCreacion(_p);
            var resultado = _p;
            _p = new Poliza();
            return resultado;
        }
    }
}
