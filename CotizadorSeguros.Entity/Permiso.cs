using System;

namespace CotizadorSeguros.Entity
{
    public class Permiso : Componente
    {
        private string _codigo;

        public Permiso() { TipoComponente = "Permiso"; }

        public Permiso(string codigo, string nombre)
        {
            _codigo = codigo;
            Nombre = nombre;
            TipoComponente = "Permiso";
        }

        public override string Codigo
        {
            get => _codigo ?? Nombre;
        }

        public void SetCodigo(string codigo) => _codigo = codigo;

        public override bool TienePermiso(string codigoPermiso)
        {
            return string.Equals(Codigo, codigoPermiso, StringComparison.OrdinalIgnoreCase);
        }
    }
}
