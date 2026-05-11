using System;

namespace CotizadorSeguros.Entity
{
    public sealed class Sesion
    {
        private static readonly Lazy<Sesion> _instance = new Lazy<Sesion>(() => new Sesion());

        public static Sesion Instancia => _instance.Value;

        public Usuario UsuarioActual { get; set; }
        public DateTime InicioSesion { get; set; }

        private Sesion() { }

        public void Inicializar(Usuario usuario)
        {
            UsuarioActual = usuario;
            InicioSesion = DateTime.Now;
        }

        public void Limpiar()
        {
            UsuarioActual = null;
            InicioSesion = DateTime.MinValue;
        }

        public bool EstaActiva => UsuarioActual != null;
    }
}
