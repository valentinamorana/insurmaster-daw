using System;

namespace CotizadorSeguros.Entity
{
    // Siniestros (M-01).
    public enum TipoSiniestro { Choque, Robo, Incendio, Granizo, Cristales, Otro }

    public enum EstadoSiniestro { Denunciado, EnEvaluacion, Aprobado, Rechazado, Pagado }

    public class Siniestro
    {
        public int Id { get; set; }
        public string Numero { get; set; }                 // SIN-yyyyMMdd-nnn
        public int ClienteId { get; set; }
        public string NombreCliente { get; set; }
        // Sin poliza ni vehiculo solo si es historico.
        public int? PolizaId { get; set; }
        public string NumeroPoliza { get; set; }
        public int? VehiculoId { get; set; }
        public string PatenteVehiculo { get; set; }
        public DateTime FechaOcurrencia { get; set; }
        public DateTime FechaDenuncia { get; set; }
        public TipoSiniestro Tipo { get; set; }
        public string Descripcion { get; set; }            // cifrada en la base
        public decimal? MontoEstimado { get; set; }
        public decimal? MontoAprobado { get; set; }
        public EstadoSiniestro Estado { get; set; }
        // Migrado de la cantidad que antes se cargaba a mano en el cliente (script 014).
        public bool EsHistorico { get; set; }
    }

    public class SiniestroHistorial
    {
        public int Id { get; set; }
        public int SiniestroId { get; set; }
        public DateTime Fecha { get; set; }
        public int? UsuarioId { get; set; }
        public string NombreUsuario { get; set; }
        public EstadoSiniestro? EstadoAnterior { get; set; }
        public EstadoSiniestro EstadoNuevo { get; set; }
        public string Comentario { get; set; }             // cifrado en la base
    }

    public class FiltroSiniestro
    {
        public EstadoSiniestro? Estado { get; set; }
        public TipoSiniestro? Tipo { get; set; }
        public DateTime? Desde { get; set; }               // por fecha de ocurrencia
        public DateTime? Hasta { get; set; }               // inclusivo
        public int? ClienteId { get; set; }
        public int? PolizaId { get; set; }
        public int Maximo { get; set; } = 500;
    }
}
