using System;

namespace CotizadorSeguros.Entity
{
    // Bloqueo temporal de una IP por actividad sospechosa (RF-03). Vigente mientras
    // Hasta es posterior a ahora; levantarlo adelanta Hasta.
    public class BloqueoIp
    {
        public int Id { get; set; }
        public string Ip { get; set; }          // cifrada en la base; se muestra al webmaster
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public string Motivo { get; set; }
        public int? LevantadoPor { get; set; }
        public string NombreLevantadoPor { get; set; }

        public bool VigenteEn(DateTime momento) => Hasta > momento;
    }
}
