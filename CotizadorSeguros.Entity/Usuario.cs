using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    public class Usuario : IAuditable
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public bool Bloqueado { get; set; }
        public int IntentosFallidos { get; set; }
        public DateTime? UltimoAcceso { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // DVH (Digito Verificador Horizontal) calculado sobre los campos
        // criticos de esta fila. Lo asigna BO_Usuario antes de persistir.
        public string DVH { get; set; }

        public List<Componente> Permisos { get; set; } = new List<Componente>();
    }
}
