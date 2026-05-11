using System;

namespace CotizadorSeguros.Entity
{
    public class Producto : IAuditable
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string TipoSeguro { get; set; }
        public decimal PrimaBase { get; set; }
        public int EdadMinima { get; set; } = 18;
        public int EdadMaxima { get; set; } = 75;
        public int AnioMinimoVehiculo { get; set; } = 1990;
        public string Descripcion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;
    }
}
