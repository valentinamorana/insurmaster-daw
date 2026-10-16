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

        // Digito Verificador Horizontal: SHA-256 de los campos criticos de la fila
        // (VerificadorIntegridad.CalcularDVH).
        public string DVH { get; set; }

        // Un modelo del anio siguiente (se permite cargarlo: AnioFabricacion hasta
        // Today.Year + 1) daba -1, que no cae en ningun rango de factor ("0-3", ...)
        // y se cotizaba con factor 1 en vez del de vehiculo nuevo. Es un 0 km.
        public int AntiguedadAnios => Math.Max(0, DateTime.Today.Year - AnioFabricacion);

        public string DescripcionCompleta => $"{Marca} {Modelo} ({AnioFabricacion}) - {Patente}";
    }
}
