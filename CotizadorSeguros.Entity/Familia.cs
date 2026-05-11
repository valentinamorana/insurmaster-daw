using System.Collections.Generic;
using System.Linq;

namespace CotizadorSeguros.Entity
{
    public class Familia : Componente
    {
        public Familia() { TipoComponente = "Familia"; }

        public Familia(string nombre)
        {
            Nombre = nombre;
            TipoComponente = "Familia";
        }

        public List<Componente> Hijos { get; set; } = new List<Componente>();

        public override string Codigo => Nombre;

        public override bool TienePermiso(string codigoPermiso)
        {
            return Hijos != null && Hijos.Any(h => h.TienePermiso(codigoPermiso));
        }
    }
}
