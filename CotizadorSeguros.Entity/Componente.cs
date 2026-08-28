using System;
using System.Collections.Generic;
using System.Linq;

namespace CotizadorSeguros.Entity
{
    // Raiz del patron Composite de seguridad. Un Componente es una Patente
    // (hoja: un permiso concreto) o una Familia (compuesto: agrupa patentes y
    // otras familias). El Usuario se cuelga indistintamente de cualquiera de
    // los dos, y quien pregunta por un permiso no necesita saber cual tiene
    // enfrente: le manda TienePatente y cada tipo sabe responder.
    public abstract class Componente : IAuditable
    {
        public const string TipoPatente = "Patente";
        public const string TipoFamilia = "Familia";

        public int Id { get; set; }
        public string Nombre { get; set; }

        // Componentes que vienen con el sistema: el ABM no los deja renombrar,
        // dar de baja ni vaciar. Evita que alguien se quede sin WEBMASTER.
        public bool EsSistema { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        // DVH de la fila. Lo asigna BO_Patente antes de persistir.
        public string DVH { get; set; }

        // Discriminador que se persiste en Componente.TipoComponente.
        public abstract string TipoComponente { get; }

        // Codigo funcional de la patente ("ABM_CLIENTE"). Las familias no
        // tienen: no otorgan permiso por si mismas, agrupan a los que si.
        public abstract string Codigo { get; }

        public bool EsFamilia => TipoComponente == TipoFamilia;

        // ---- Operaciones del composite ----
        // Las tres son puntos de entrada publicos que arrancan el recorrido con
        // un set de visitados. Ese set no es paranoia: si alguien arma un ciclo
        // tocando FamiliaHijo por fuera de la aplicacion, la recursion sin guarda
        // se cuelga en un StackOverflow que tira el worker process entero.

        // Pregunta central del arbol: ¿este componente otorga esta patente?
        public bool TienePatente(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return false;
            return Evaluar(codigo, new HashSet<int>());
        }

        // Todas las patentes hoja alcanzables, sin repetidos.
        public List<Patente> PatentesEfectivas()
        {
            var encontradas = new Dictionary<string, Patente>(StringComparer.OrdinalIgnoreCase);
            Recolectar(encontradas, new HashSet<int>());
            return encontradas.Values
                              .OrderBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase)
                              .ToList();
        }

        // ¿Contiene al componente dado, directa o transitivamente? Lo usa
        // BO_Patente para rechazar ciclos antes de grabar un vinculo.
        public bool ContieneA(int componenteId) => Contiene(componenteId, new HashSet<int>());

        public int CantidadPatentes => PatentesEfectivas().Count;

        internal abstract bool Evaluar(string codigo, ISet<int> visitados);
        internal abstract void Recolectar(IDictionary<string, Patente> encontradas, ISet<int> visitados);
        internal abstract bool Contiene(int componenteId, ISet<int> visitados);

        public override string ToString() => Nombre;
    }
}
