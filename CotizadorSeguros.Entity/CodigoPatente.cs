namespace CotizadorSeguros.Entity
{
    // Auditoria A-25: los codigos de las patentes, en un solo lugar. Son los de
    // Componente.Codigo en la base: las paginas los exigen en PatentesRequeridas y la BO los
    // repite en cada operacion. Un error de tipeo ahora no compila.
    //
    // Una patente nueva se agrega aca y en DatosSemilla.PatentesNuevas. CodigoPatenteTests
    // compara esta clase con la semilla.
    public static class CodigoPatente
    {
        public const string AbmCliente = "ABM_CLIENTE";
        public const string AbmVehiculo = "ABM_VEHICULO";
        public const string Cotizar = "COTIZAR";
        public const string EmitirPoliza = "EMITIR_POLIZA";
        public const string EndosarPoliza = "ENDOSAR_POLIZA";
        public const string DenunciarSiniestro = "DENUNCIAR_SINIESTRO";
        public const string ResolverSiniestro = "RESOLVER_SINIESTRO";
        public const string RegistrarPago = "REGISTRAR_PAGO";
        public const string VerReportes = "VER_REPORTES";

        public const string AbmProducto = "ABM_PRODUCTO";
        public const string AbmCobertura = "ABM_COBERTURA";
        public const string AbmFactor = "ABM_FACTOR";
        public const string AbmDescuento = "ABM_DESCUENTO";

        public const string AbmUsuario = "ABM_USUARIO";
        public const string AbmFamilia = "ABM_FAMILIA";
        public const string AbmPatente = "ABM_PATENTE";
        public const string AbmIdioma = "ABM_IDIOMA";
        public const string AbmChatbot = "ABM_CHATBOT";
        public const string VerBitacora = "VER_BITACORA";

        public const string Webmaster = "WEBMASTER";
        public const string BloquearUsuario = "BLOQUEAR_USUARIO";
        public const string GestionarIncidencias = "GESTIONAR_INCIDENCIAS";
    }
}
