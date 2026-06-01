using System;

namespace CotizadorSeguros.Entity
{
    // Snapshot inmutable (append-only) del estado de una poliza en cada endoso.
    // Revision 0 = emision; 1,2,3... = cada endoso. La tabla Poliza sigue siendo
    // el "head" (estado actual); PolizaVersion es el historial reconstruible.
    public class PolizaVersion
    {
        public int Id { get; set; }
        public int PolizaId { get; set; }
        public int NumeroRevision { get; set; }
        public string NumeroEndoso { get; set; }      // "EMISION" para rev 0, si no "E001"...
        public int? EndosoId { get; set; }             // FK al registro de cambio (EndosoPoliza)
        public TipoEndoso TipoEndoso { get; set; }
        public DateTime FechaVigencia { get; set; }
        public int TipoCoberturaId { get; set; }
        public decimal Prima { get; set; }             // prima total vigente en esta version
        public decimal PrimaAjuste { get; set; }       // diferencial prorrateado (+/-) del endoso
        public EstadoPoliza Estado { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string SnapshotVehiculos { get; set; }  // "AB123CD:40000.00;EF456GH:80000.00"
        public string Motivo { get; set; }
        public int? EmitidoPor { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public string DVH { get; set; }

        // No persistido: nombre de cobertura para la UI (lo llena un JOIN en el DAL).
        public string NombreCobertura { get; set; }
    }
}
