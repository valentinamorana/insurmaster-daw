using System;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Descuentos
{
    public class DescuentoPorcentaje : ICalculadorDescuento
    {
        public Descuento Descuento { get; }

        public DescuentoPorcentaje(Descuento d) { Descuento = d; }

        public decimal Calcular(decimal primaBase)
        {
            var pct = Math.Max(0m, Math.Min(100m, Descuento.Valor));
            return Math.Round(primaBase * (pct / 100m), 2);
        }

        public bool EsAplicable(decimal primaBase, Cliente cliente, int cantidadVehiculos)
        {
            if (!Descuento.VigenteHoy() || !Descuento.Activo) return false;
            return EvaluarReglaPorCodigo(Descuento.Codigo, primaBase, cliente, cantidadVehiculos);
        }

        public string Descripcion() => $"{Descuento.Nombre} ({Descuento.Valor}%)";

        internal static bool EvaluarReglaPorCodigo(string codigo, decimal primaBase, Cliente cliente, int cantidadVehiculos)
        {
            switch (codigo)
            {
                case "BUEN_CONDUCTOR":
                    return cliente != null && cliente.Edad >= 25 && !cliente.AntecedentesNegativos && cliente.CantidadSiniestros == 0;
                case "CLIENTE_ANTIGUO":
                    return cliente != null && (DateTime.Today - cliente.FechaCreacion).TotalDays >= 365 * 2;
                case "CLIENTE_NUEVO":
                    return cliente != null && (DateTime.Today - cliente.FechaCreacion).TotalDays < 180;
                case "MULTIPLES_VEH":
                case "MULTIPLE_VEH":   // codigo con el que lo siembra DatosSemilla
                    return cantidadVehiculos >= 3;
                case "PAGO_ANUAL":
                case "VEHICULO_NUEVO":
                case "VEHICULO_ALARMA":
                case "PRIMA_ALTA":
                    return true;  // se evalua en otra capa o siempre aplica
                default:
                    return true;
            }
        }
    }
}
