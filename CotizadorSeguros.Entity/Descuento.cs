using System;

namespace CotizadorSeguros.Entity
{
    public class Descuento : IAuditable
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public TipoDescuento Tipo { get; set; }
        public decimal Valor { get; set; }
        public decimal? ValorExtra { get; set; }
        public decimal? MontoMinimo { get; set; }
        public DateTime? FechaInicioVigencia { get; set; }
        public DateTime? FechaFinVigencia { get; set; }
        public bool RequiereAprobacion { get; set; }
        public string Descripcion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        public bool VigenteHoy()
        {
            var hoy = DateTime.Today;
            if (FechaInicioVigencia.HasValue && hoy < FechaInicioVigencia.Value.Date) return false;
            if (FechaFinVigencia.HasValue && hoy > FechaFinVigencia.Value.Date) return false;
            return true;
        }
    }
}
