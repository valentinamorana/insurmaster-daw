using System;

namespace CotizadorSeguros.Entity
{
    public class TipoCobertura : IAuditable
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public CategoriaCobertura Tipo { get; set; }
        public decimal PorcentajePrima { get; set; }
        public decimal? MontoFijo { get; set; }
        public decimal? Franquicia { get; set; }
        public decimal? LimiteCobertura { get; set; }
        public decimal SumaAsegurada { get; set; }
        public decimal PrimaBase { get; set; }
        public string Descripcion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;
    }
}
