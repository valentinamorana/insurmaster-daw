using System;

namespace CotizadorSeguros.Entity
{
    public class PolizaVehiculo
    {
        public int Id { get; set; }
        public int PolizaId { get; set; }
        public int VehiculoId { get; set; }
        public Vehiculo Vehiculo { get; set; }

        public decimal PrimaVehiculo { get; set; }
        public DateTime? FechaBaja { get; set; }
        public string MotivoBaja { get; set; }

        public bool Activo => !FechaBaja.HasValue;
    }
}
