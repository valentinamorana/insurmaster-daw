using System;
using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Builders
{
    public class CotizacionBuilder
    {
        private Cotizacion _c = new Cotizacion();
        private static readonly Random _rand = new Random();
        public const int DiasValidez = 15;

        public CotizacionBuilder ConCliente(int clienteId)
        {
            _c.ClienteId = clienteId;
            return this;
        }

        public CotizacionBuilder ConProducto(int productoId)
        {
            _c.ProductoId = productoId;
            return this;
        }

        public CotizacionBuilder ConTipoCobertura(int tipoCoberturaId)
        {
            _c.TipoCoberturaId = tipoCoberturaId;
            return this;
        }

        public CotizacionBuilder ConVigencia(int meses)
        {
            _c.VigenciaMeses = meses;
            // Validez de la oferta (regla de negocio: 15 dias). Antes duraba lo
            // mismo que la poliza cotizada, y un precio de hace un anio seguia emitible.
            _c.VigenteHasta = DateTime.Today.AddDays(DiasValidez);
            return this;
        }

        public CotizacionBuilder ConVehiculos(List<CotizacionVehiculo> vehiculos)
        {
            _c.Vehiculos = vehiculos ?? new List<CotizacionVehiculo>();
            return this;
        }

        public CotizacionBuilder ConFactorCliente(FactorRiesgoCliente fc)
        {
            _c.FactoresCliente = fc;
            _c.FactorClienteTotal = fc?.FactorTotal ?? 1m;
            return this;
        }

        public CotizacionBuilder ConDescuentos(List<CotizacionDescuento> descuentos, decimal montoTotal)
        {
            _c.Descuentos = descuentos ?? new List<CotizacionDescuento>();
            _c.MontoDescuentos = montoTotal;
            return this;
        }

        public CotizacionBuilder ConPrimas(decimal primaBase, decimal primaFinal)
        {
            _c.PrimaBase = primaBase;
            _c.PrimaFinal = primaFinal;
            return this;
        }

        public Cotizacion Build()
        {
            if (string.IsNullOrEmpty(_c.NumeroCotizacion))
                _c.NumeroCotizacion = "COT-" + DateTime.Now.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" + _rand.Next(100, 999);
            _c.Fecha = DateTime.Now;
            _c.Estado = EstadoCotizacion.Activa;
            Auditoria.AsignarCreacion(_c);
            var resultado = _c;
            _c = new Cotizacion();
            return resultado;
        }
    }
}
