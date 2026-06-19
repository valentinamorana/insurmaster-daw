namespace CotizadorSeguros.Entity
{
    public class ResultadoAcceso
    {
        public bool Exito { get; private set; }
        public Usuario Usuario { get; private set; }
        public string MensajeError { get; private set; }

        public static ResultadoAcceso Exitoso(Usuario u) =>
            new ResultadoAcceso { Exito = true, Usuario = u };

        public static ResultadoAcceso Fallido(string mensaje) =>
            new ResultadoAcceso { Exito = false, MensajeError = mensaje };
    }
}
