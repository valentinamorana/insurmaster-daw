namespace CotizadorSeguros.Entity
{
    public class FactorRiesgoCliente
    {
        public int Id { get; set; }
        public int CotizacionId { get; set; }
        public decimal FactorEdad { get; set; } = 1m;
        public decimal FactorAntecedentes { get; set; } = 1m;
        public decimal FactorHistorial { get; set; } = 1m;
        public decimal FactorTotal { get; set; } = 1m;
    }
}
