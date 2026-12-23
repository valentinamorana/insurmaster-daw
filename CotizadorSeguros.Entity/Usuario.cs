using System;
using System.Collections.Generic;
using System.Linq;

namespace CotizadorSeguros.Entity
{
    public class Usuario : IAuditable
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public bool Bloqueado { get; set; }
        // Bloqueo hecho a mano por el webmaster (SeguridadUsuarios.aspx), no por
        // intentos fallidos: no vence solo y cierra las sesiones abiertas.
        public bool BloqueoManual { get; set; }
        public int IntentosFallidos { get; set; }
        // A-01: la contrasena la eligio otra persona (la semilla o un administrador):
        // hay que cambiarla en el proximo ingreso antes de usar el sistema.
        public bool DebeCambiarClave { get; set; }
        public DateTime? UltimoAcceso { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // DVH (Digito Verificador Horizontal) calculado sobre los campos
        // criticos de esta fila. Lo asigna BO_Usuario antes de persistir.
        public string DVH { get; set; }

        // Componentes asignados: familias, patentes sueltas o una mezcla. El
        // usuario no distingue, y esa es la gracia del composite.
        public List<Componente> Componentes { get; set; } = new List<Componente>();

        public bool TienePatente(string codigo)
        {
            if (Componentes == null || string.IsNullOrWhiteSpace(codigo)) return false;
            return Componentes.Exists(c => c.TienePatente(codigo));
        }

        // Permisos efectivos: el aplanado de todo el arbol que cuelga del usuario.
        public List<Patente> PatentesEfectivas()
        {
            if (Componentes == null) return new List<Patente>();
            return Componentes.SelectMany(c => c.PatentesEfectivas())
                              .GroupBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase)
                              .Select(g => g.First())
                              .OrderBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase)
                              .ToList();
        }


        public override string ToString() => NombreUsuario;
    }
}
