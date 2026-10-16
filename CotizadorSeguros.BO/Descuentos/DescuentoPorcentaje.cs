using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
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

        public bool EsAplicable(decimal primaBase, Cliente cliente, IReadOnlyList<Vehiculo> vehiculos)
        {
            if (!Descuento.VigenteHoy() || !Descuento.Activo) return false;
            return EvaluarReglaPorCodigo(Descuento, primaBase, cliente, vehiculos);
        }

        public string Descripcion() => $"{Descuento.Nombre} ({Descuento.Valor}%)";

        // Antiguedad (en anios) hasta la que un vehiculo cuenta como nuevo: el mismo
        // tramo "0-3" del factor de antiguedad de la semilla.
        private const int AniosVehiculoNuevo = 3;

        // Regla de negocio de cada codigo de descuento. La vigencia (fechas) y el
        // estado del descuento ya los controla EsAplicable; la aprobacion la controla
        // BO_Cotizacion. Aca solo va la condicion propia de cada descuento.
        //
        // Un codigo sin regla NO aplica. Antes el default era "true": cualquier
        // descuento cargado desde el ABM (o un codigo mal escrito) se aplicaba a todas
        // las cotizaciones sin condicion. Un descuento nuevo necesita su regla aca.
        internal static bool EvaluarReglaPorCodigo(Descuento descuento, decimal primaBase, Cliente cliente, IReadOnlyList<Vehiculo> vehiculos)
        {
            var cantidadVehiculos = vehiculos?.Count ?? 0;
            switch ((descuento.Codigo ?? "").Trim().ToUpperInvariant())
            {
                // ---- Codigos de la semilla (DatosSemilla.SembrarDescuentos) ----

                // "10% off en la primera contratacion": el cliente no tiene ninguna
                // poliza emitida (las anuladas no cuentan: nunca tuvieron efecto).
                case "PROMO_BIENVENIDA":
                    return cliente != null && ContarPolizas(cliente.Id).Emitidas == 0;

                // "15% off al asegurar 2 o mas vehiculos". Antes pedia 3, contra lo que
                // dice la semilla.
                case "MULTIPLE_VEH":
                case "MULTIPLES_VEH":
                    return cantidadVehiculos >= 2;

                // "5% off para renovaciones de clientes activos": cliente activo que ya
                // tuvo una poliza que cumplio (o esta cumpliendo) su vigencia. Las
                // canceladas, anuladas o suspendidas no lo hacen cliente fiel.
                // Excluye a PROMO_BIENVENIDA: o es la primera contratacion o es una
                // renovacion.
                case "FIDELIDAD":
                    return cliente != null && cliente.Activo && ContarPolizas(cliente.Id).Cumplidas > 0;

                // Promocion de temporada: su unica condicion es el rango de fechas, que
                // ya se valido con VigenteHoy().
                case "PROMO_OTONO":
                    return true;

                // El escalonado tiene su mecanica en DescuentoEscalonado (tramos por
                // monto) y requiere aprobacion: no hay condicion adicional del cliente.
                case "ESCALONADO_PREMIUM":
                    return true;

                // ---- Codigos que no estan en la semilla pero ya tenian regla ----

                case "BUEN_CONDUCTOR":
                    return cliente != null && cliente.Edad >= 25 && !cliente.AntecedentesNegativos && cliente.CantidadSiniestros == 0;
                case "CLIENTE_ANTIGUO":
                    return cliente != null && (DateTime.Today - cliente.FechaCreacion).TotalDays >= 365 * 2;
                case "CLIENTE_NUEVO":
                    return cliente != null && (DateTime.Today - cliente.FechaCreacion).TotalDays < 180;

                // Todos los vehiculos cotizados son nuevos (tramo "0-3" de antiguedad).
                case "VEHICULO_NUEVO":
                    return cantidadVehiculos > 0 && vehiculos.All(v => v.AntiguedadAnios <= AniosVehiculoNuevo);

                // Prima alta: usa MontoMinimo del descuento como umbral. Sin umbral
                // cargado no hay forma de saber que es "alta" y no aplica.
                case "PRIMA_ALTA":
                    return descuento.MontoMinimo.HasValue && primaBase >= descuento.MontoMinimo.Value;

                // Sin datos para evaluarlas, NO aplican (antes devolvian true):
                //  - PAGO_ANUAL: la forma de pago se elige recien al emitir la poliza
                //    (BO_Poliza.Emitir), despues de cotizar; aplicarlo en la cotizacion
                //    regalaba el descuento aunque despues se pagara en cuotas.
                //  - VEHICULO_ALARMA: el vehiculo no registra si tiene alarma.
                case "PAGO_ANUAL":
                case "VEHICULO_ALARMA":
                    return false;

                default:
                    return false;
            }
        }

        // Polizas previas del cliente: Emitidas = todas menos las anuladas;
        // Cumplidas = las vigentes, renovadas o vencidas (no canceladas ni suspendidas).
        private static (int Emitidas, int Cumplidas) ContarPolizas(int clienteId)
        {
            new DAL_Poliza().ContarPolizasDeCliente(clienteId, out var emitidas, out var cumplidas);
            return (emitidas, cumplidas);
        }
    }
}
