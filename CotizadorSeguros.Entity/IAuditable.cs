using System;

namespace CotizadorSeguros.Entity
{
    public interface IAuditable
    {
        DateTime FechaCreacion { get; set; }
        DateTime? FechaModificacion { get; set; }
        int? CreadoPor { get; set; }
        int? ModificadoPor { get; set; }
        bool Activo { get; set; }
    }
}
