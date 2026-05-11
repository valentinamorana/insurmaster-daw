using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public class DescuentoEscalonado : ICalculadorDescuento
    {
        public Descuento Descuento { get; }

        public DescuentoEscalonado(Descuento d) { Descuento = d; }

        public decimal Calcular(decimal primaBase)
        {
            var pctBase = Descuento.Valor;
            var pctExtra = Descuento.ValorExtra ?? 0m;
            var minimo = Descuento.MontoMinimo ?? 0m;

            var pct = primaBase >= minimo * 2m ? pctExtra : pctBase;
            pct = Math.Max(0m, Math.Min(100m, pct));
            return Math.Round(primaBase * (pct / 100m), 2);
        }

        public bool EsAplicable(decimal primaBase, Cliente cliente, int cantidadVehiculos)
        {
            if (!Descuento.VigenteHoy() || !Descuento.Activo) return false;
            if (Descuento.MontoMinimo.HasValue && primaBase < Descuento.MontoMinimo.Value) return false;
            return DescuentoPorcentaje.EvaluarReglaPorCodigo(Descuento.Codigo, primaBase, cliente, cantidadVehiculos);
        }

        public string Descripcion() =>
            $"{Descuento.Nombre} (escalonado: {Descuento.Valor}% / {Descuento.ValorExtra ?? 0m}%)";
    }
}
