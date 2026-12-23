namespace CotizadorSeguros.Entity
{
    public enum CategoriaCobertura
    {
        ResponsabilidadCivil = 1,
        TercerosCompletos = 2,
        TodoRiesgo = 3
    }

    public enum TipoFactor
    {
        Edad = 1,
        Zona = 2,
        AntiguedadVehiculo = 3,
        TipoVehiculo = 4,
        Antecedentes = 5,
        Historial = 6
    }

    public enum EstadoCotizacion
    {
        Activa = 1,
        Convertida = 2,
        Vencida = 3,
        Cancelada = 4
    }

    // Poliza.EstadoPago (A-19). Acompana a las cuotas (M-04): PENDIENTE al emitir;
    // AL_DIA despues de un pago si no hay cuotas en mora; EN_MORA al suspenderse por
    // mora o si despues de un pago sigue en mora; PAGADA con todas las cuotas pagas.
    // Los valores son los del CHECK CK_Poliza_EstadoPago (script 017).
    public static class EstadoPagoPoliza
    {
        public const string Pendiente = "PENDIENTE";
        public const string AlDia = "AL_DIA";
        public const string EnMora = "EN_MORA";
        public const string Pagada = "PAGADA";
    }

    public enum EstadoPoliza
    {
        Vigente = 1,
        Anulada = 2,
        Vencida = 3,
        Suspendida = 4,
        Cancelada = 5,
        Renovada = 6
    }

    public enum TipoDescuento
    {
        Porcentaje = 1,
        MontoFijo = 2,
        Escalonado = 3
    }

    public enum TipoEndoso
    {
        Activar = 1,
        Suspender = 2,
        Cancelar = 3,
        Renovar = 4,
        CambiarCobertura = 5,
        AltaVehiculo = 6,
        BajaVehiculo = 7
    }
}
