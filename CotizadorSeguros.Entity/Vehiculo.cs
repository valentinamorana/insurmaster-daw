using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public class Vehiculo : IAuditable
    {
        public int Id { get; set; }
        public string Patente { get; set; }
        public string Marca { get; set; }
        public string Modelo { get; set; }
        public int AnioFabricacion { get; set; }
        public string NumeroMotor { get; set; }
        public string NumeroChasis { get; set; }
        public string TipoVehiculo { get; set; } = "SEDAN";
        public decimal? ValorMercado { get; set; }
        public decimal? ValorAsegurado { get; set; }
        public bool Validado { get; set; } = true;

        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // Digito Verificador Horizontal (Modulo 11 de los campos criticos).
        public string DVH { get; set; }

        public int AntiguedadAnios => DateTime.Today.Year - AnioFabricacion;

        public string DescripcionCompleta => $"{Marca} {Modelo} ({AnioFabricacion}) - {Patente}";
    }
}
