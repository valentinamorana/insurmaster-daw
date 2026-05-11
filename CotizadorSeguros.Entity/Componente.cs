using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public abstract class Componente : IAuditable
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string TipoComponente { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        public List<Usuario> Usuarios { get; set; } = new List<Usuario>();

        public abstract string Codigo { get; }

        public abstract bool TienePermiso(string codigoPermiso);
    }
}
