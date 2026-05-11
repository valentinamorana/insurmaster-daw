using CotizadorSeguros.BO.Builders;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Factories
{
    public static class PolizaFactory
    {
        public static Poliza CrearDesdeCotizacion(Cotizacion c, string formaPago = "CONTADO", string estadoPago = "PENDIENTE")
        {
            return new PolizaBuilder()
                .DesdeCotizacion(c)
                .ConVehiculosDe(c)
                .ConFormaPago(formaPago)
                .ConEstadoPago(estadoPago)
                .Build();
        }
    }
}
