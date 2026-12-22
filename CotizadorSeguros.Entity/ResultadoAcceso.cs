namespace CotizadorSeguros.Entity
{
    // Lo que falta para entrar despues de una contrasena correcta (M-02).
    public enum PasoAcceso
    {
        Ninguno,            // ya puede entrar
        CodigoDobleFactor,  // tiene que escribir el codigo de su app (o uno de recuperacion)
        AltaDobleFactor     // todavia no configuro el doble factor: lo da de alta ahora
    }

    public class ResultadoAcceso
    {
        public bool Exito { get; private set; }
        public Usuario Usuario { get; private set; }
        public string MensajeError { get; private set; }

        // Contrasena correcta pero falta el segundo paso: Exito es false (todavia no
        // hay sesion) y no hay mensaje de error.
        public PasoAcceso PasoPendiente { get; private set; }
        public bool RequiereSegundoPaso => PasoPendiente != PasoAcceso.Ninguno;

        public static ResultadoAcceso Exitoso(Usuario u) =>
            new ResultadoAcceso { Exito = true, Usuario = u };

        public static ResultadoAcceso Fallido(string mensaje) =>
            new ResultadoAcceso { Exito = false, MensajeError = mensaje };

        public static ResultadoAcceso Pendiente(Usuario u, PasoAcceso paso) =>
            new ResultadoAcceso { Exito = false, Usuario = u, PasoPendiente = paso };
    }
}
