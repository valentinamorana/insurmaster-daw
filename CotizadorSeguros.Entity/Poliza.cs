using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public class Poliza : IAuditable
    {
        public int Id { get; set; }
        public string NumeroPoliza { get; set; }

        public int CotizacionId { get; set; }

        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        public int ProductoId { get; set; }
        public Producto Producto { get; set; }

        public int TipoCoberturaId { get; set; }
        public TipoCobertura TipoCobertura { get; set; }

        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public decimal Prima { get; set; }
        public EstadoPoliza Estado { get; set; } = EstadoPoliza.Vigente;
        public string FormaPago { get; set; } = "CONTADO";
        public string EstadoPago { get; set; } = EstadoPagoPoliza.Pendiente;

        public DateTime? FechaActivacion { get; set; }
        public DateTime? FechaSuspension { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string MotivoCancelacion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // Digito Verificador Horizontal: SHA-256 de los campos criticos de la fila
        // (VerificadorIntegridad.CalcularDVH).
        public string DVH { get; set; }

        public List<PolizaVehiculo> Vehiculos { get; set; } = new List<PolizaVehiculo>();
        public List<EndosoPoliza> Endosos { get; set; } = new List<EndosoPoliza>();

        public bool EsFlota => Vehiculos != null && Vehiculos.Count > 1;
        public bool EstaVigente => Activo && (Estado == EstadoPoliza.Vigente || Estado == EstadoPoliza.Renovada);
    }
}
