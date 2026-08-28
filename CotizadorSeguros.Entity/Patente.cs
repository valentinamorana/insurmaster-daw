using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Hoja del composite: un permiso concreto, identificado por su Codigo
    // ("ABM_CLIENTE"). Es lo que las paginas exigen en PatentesRequeridas.
    public class Patente : Componente
    {
        private string _codigo;

        public Patente() { }

        public Patente(string codigo, string nombre)
        {
            _codigo = codigo;
            Nombre = nombre;
        }

        public override string TipoComponente => TipoPatente;

        public override string Codigo => _codigo;

        public void SetCodigo(string codigo) => _codigo = codigo;

        internal override bool Evaluar(string codigo, ISet<int> visitados)
        {
            return string.Equals(Codigo, codigo, StringComparison.OrdinalIgnoreCase);
        }

        internal override void Recolectar(IDictionary<string, Patente> encontradas, ISet<int> visitados)
        {
            if (!string.IsNullOrWhiteSpace(Codigo)) encontradas[Codigo] = this;
        }

        // Una hoja no contiene a nadie.
        internal override bool Contiene(int componenteId, ISet<int> visitados) => false;

        public override string ToString() => $"{Codigo} - {Nombre}";
    }
}
