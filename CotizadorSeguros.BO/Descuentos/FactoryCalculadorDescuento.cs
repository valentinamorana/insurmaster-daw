using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public static class FactoryCalculadorDescuento
    {
        public static ICalculadorDescuento Crear(Descuento descuento)
        {
            switch (descuento.Tipo)
            {
                case TipoDescuento.Porcentaje: return new DescuentoPorcentaje(descuento);
                case TipoDescuento.MontoFijo: return new DescuentoMontoFijo(descuento);
                case TipoDescuento.Escalonado: return new DescuentoEscalonado(descuento);
                default: throw new ArgumentException("Tipo de descuento no soportado: " + descuento.Tipo);
            }
        }
    }
}
