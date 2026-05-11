using System;

namespace CotizadorSeguros.Entity
{
    public class EndosoPoliza
    {
        public int Id { get; set; }
        public int PolizaId { get; set; }
        public TipoEndoso TipoEndoso { get; set; }
        public DateTime FechaEndoso { get; set; } = DateTime.Now;
        public int? EmitidoPor { get; set; }
        public string Motivo { get; set; }
        public string DatosAnteriores { get; set; }
        public string DatosNuevos { get; set; }
        public bool Revertido { get; set; }
        public DateTime? FechaReversion { get; set; }
    }
}
