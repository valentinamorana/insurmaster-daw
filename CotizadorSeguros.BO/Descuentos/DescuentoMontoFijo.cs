using System;
using System.Collections.Generic;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public class DescuentoMontoFijo : ICalculadorDescuento
    {
        public Descuento Descuento { get; }

        public DescuentoMontoFijo(Descuento d) { Descuento = d; }

        public decimal Calcular(decimal primaBase)
        {
            return Math.Min(Descuento.Valor, primaBase);
        }

        public bool EsAplicable(decimal primaBase, Cliente cliente, IReadOnlyList<Vehiculo> vehiculos)
        {
            if (!Descuento.VigenteHoy() || !Descuento.Activo) return false;
            if (primaBase < Descuento.Valor) return false;
            return DescuentoPorcentaje.EvaluarReglaPorCodigo(Descuento, primaBase, cliente, vehiculos);
        }

        public string Descripcion() => $"{Descuento.Nombre} (${Descuento.Valor:N2})";
    }
}
