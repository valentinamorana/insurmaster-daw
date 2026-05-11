namespace CotizadorSeguros.Entity
{
    public class CotizacionVehiculo
    {
        public int Id { get; set; }
        public int CotizacionId { get; set; }
        public int VehiculoId { get; set; }
        public Vehiculo Vehiculo { get; set; }

        public decimal PrimaVehiculo { get; set; }
        public decimal FactorAntiguedad { get; set; } = 1m;
        public decimal FactorTipoVehiculo { get; set; } = 1m;
        public decimal FactorZona { get; set; } = 1m;
        public decimal FactorVehiculoTotal { get; set; } = 1m;
    }
}
