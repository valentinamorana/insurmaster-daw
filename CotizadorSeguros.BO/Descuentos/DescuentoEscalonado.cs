using System;
using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    // Descuento por tramos: Valor es el porcentaje base, que se aplica sobre toda la
    // prima, y ValorExtra un porcentaje adicional que se aplica sobre la parte de la
    // prima que supera MontoMinimo (el umbral del tramo). Ej. ESCALONADO_PREMIUM:
    // "8% base, 4% adicional sobre primas mayores a $100.000".
    //
    // Antes, con prima >= 2 * MontoMinimo se aplicaba SOLO ValorExtra (4%) en vez de
    // base + extra: el cliente de prima mas alta recibia la mitad del descuento.
    //
    // El adicional va sobre el excedente (como un tramo de impuesto) y no sobre toda
    // la prima: asi el descuento crece de forma continua. Con el 12% sobre toda la
    // prima al cruzar el umbral, una prima de $100.001 terminaba pagando menos que
    // una de $99.999 (saltaba $4.000 de descuento por $2 de prima).
    public class DescuentoEscalonado : ICalculadorDescuento
    {
        public Descuento Descuento { get; }

        public DescuentoEscalonado(Descuento d) { Descuento = d; }

        public decimal Calcular(decimal primaBase)
        {
            if (primaBase <= 0m) return 0m;
            var pctBase = Acotar(Descuento.Valor);
            var pctExtra = Acotar(Descuento.ValorExtra ?? 0m);
            var umbral = Math.Max(0m, Descuento.MontoMinimo ?? 0m);

            var excedente = Math.Max(0m, primaBase - umbral);
            var monto = primaBase * (pctBase / 100m) + excedente * (pctExtra / 100m);
            return Math.Round(Math.Min(monto, primaBase), 2);
        }

        public bool EsAplicable(decimal primaBase, Cliente cliente, IReadOnlyList<Vehiculo> vehiculos)
        {
            if (!Descuento.VigenteHoy() || !Descuento.Activo) return false;
            // MontoMinimo ya no corta la aplicacion: es el umbral desde el que corre
            // el adicional. El porcentaje base vale para cualquier prima.
            return DescuentoPorcentaje.EvaluarReglaPorCodigo(Descuento, primaBase, cliente, vehiculos);
        }

        public string Descripcion() =>
            $"{Descuento.Nombre} (escalonado: {Descuento.Valor}% + {Descuento.ValorExtra ?? 0m}% sobre {Descuento.MontoMinimo ?? 0m:N0})";

        private static decimal Acotar(decimal pct) => Math.Max(0m, Math.Min(100m, pct));
    }
}
