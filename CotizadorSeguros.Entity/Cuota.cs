using System;

namespace CotizadorSeguros.Entity
{
    public enum EstadoCuota { Pendiente, Pagada, Vencida }

    public enum MedioPago { Efectivo, Transferencia, TarjetaDebito, TarjetaCredito }

    // Una cuota de la prima de una poliza (M-04).
    public class Cuota
    {
        public int Id { get; set; }
        public int PolizaId { get; set; }
        public int Numero { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal Importe { get; set; }
        public EstadoCuota Estado { get; set; }
        public DateTime? FechaPago { get; set; }
        public MedioPago? MedioPago { get; set; }

        // De la poliza (solo lectura, para las pantallas).
        public string NumeroPoliza { get; set; }
        public string NombreCliente { get; set; }
        public EstadoPoliza EstadoPoliza { get; set; }
        public DateTime? FechaCancelacionPoliza { get; set; }
        public int TotalCuotas { get; set; }

        // El control diario guarda el estado Vencida; hasta que corre, se resuelve al leer.
        public EstadoCuota EstadoAl(DateTime dia) =>
            Estado == EstadoCuota.Pendiente && FechaVencimiento.Date < dia.Date ? EstadoCuota.Vencida : Estado;

        public int DiasDeAtraso(DateTime dia) =>
            EstadoAl(dia) == EstadoCuota.Vencida ? (dia.Date - FechaVencimiento.Date).Days : 0;

        // De una poliza cancelada solo se cobra lo que vencio hasta la cancelacion.
        public bool EsExigible =>
            (EstadoPoliza != EstadoPoliza.Cancelada && EstadoPoliza != EstadoPoliza.Anulada)
            || (FechaCancelacionPoliza.HasValue && FechaVencimiento.Date <= FechaCancelacionPoliza.Value.Date);
    }

    // Reporte de mora (RF-08): una fila por poliza con cuotas vencidas.
    public class PolizaEnMora
    {
        public int Id { get; set; }
        public string NumeroPoliza { get; set; }
        public string Cliente { get; set; }
        public EstadoPoliza Estado { get; set; }
        public int Cuotas { get; set; }
        public decimal Importe { get; set; }
        public int Dias { get; set; }          // atraso de la mas vieja
    }
}
