using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public class Cotizacion : IAuditable
    {
        public int Id { get; set; }
        public string NumeroCotizacion { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;

        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        public int ProductoId { get; set; }
        public Producto Producto { get; set; }

        public int TipoCoberturaId { get; set; }
        public TipoCobertura TipoCobertura { get; set; }

        public int VigenciaMeses { get; set; } = 12;
        public DateTime VigenteHasta { get; set; }

        public decimal PrimaBase { get; set; }
        public decimal FactorClienteTotal { get; set; } = 1m;
        public decimal MontoDescuentos { get; set; }
        public decimal PrimaFinal { get; set; }
        public EstadoCotizacion Estado { get; set; } = EstadoCotizacion.Activa;

        public List<CotizacionVehiculo> Vehiculos { get; set; } = new List<CotizacionVehiculo>();
        public List<CotizacionDescuento> Descuentos { get; set; } = new List<CotizacionDescuento>();
        public FactorRiesgoCliente FactoresCliente { get; set; }
        public List<Poliza> Polizas { get; set; } = new List<Poliza>();

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // Digito Verificador Horizontal (Modulo 11 de los campos criticos).
        public string DVH { get; set; }

        public int CantidadVehiculos => Vehiculos?.Count ?? 0;
        public bool EsFlota => CantidadVehiculos > 1;
    }
}
