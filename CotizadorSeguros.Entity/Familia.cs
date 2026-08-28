using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Compuesto: agrupa patentes y otras familias. Responde TienePatente
    // delegando en sus hijos, sin saber de que tipo es cada uno.
    public class Familia : Componente
    {
        public Familia() { }

        public Familia(string nombre)
        {
            Nombre = nombre;
        }

        public List<Componente> Hijos { get; set; } = new List<Componente>();

        public int CantidadComponentes => Hijos.Count;

        public override string TipoComponente => TipoFamilia;

        // Una familia no otorga permiso por si misma: lo hacen sus hojas.
        public override string Codigo => null;

        public void AgregarHijo(Componente hijo)
        {
            if (hijo == null) return;
            if (Hijos.Exists(h => h.Id == hijo.Id)) return;
            Hijos.Add(hijo);
        }

        internal override bool Evaluar(string codigo, ISet<int> visitados)
        {
            if (!visitados.Add(Id)) return false;
            return Hijos.Exists(h => h.Evaluar(codigo, visitados));
        }

        internal override void Recolectar(IDictionary<string, Patente> encontradas, ISet<int> visitados)
        {
            if (!visitados.Add(Id)) return;
            foreach (var hijo in Hijos) hijo.Recolectar(encontradas, visitados);
        }

        internal override bool Contiene(int componenteId, ISet<int> visitados)
        {
            if (!visitados.Add(Id)) return false;
            return Hijos.Exists(h => h.Id == componenteId || h.Contiene(componenteId, visitados));
        }

        public override string ToString() => $"{Nombre} ({Hijos.Count})";
    }
}
