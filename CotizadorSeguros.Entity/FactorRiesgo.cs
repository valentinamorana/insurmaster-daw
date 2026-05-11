using System;

namespace CotizadorSeguros.Entity
{
    public class FactorRiesgo : IAuditable
    {
        public int Id { get; set; }
        public TipoFactor Tipo { get; set; }
        public string Clave { get; set; }
        public decimal Multiplicador { get; set; }
        public string Descripcion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;
    }
}
