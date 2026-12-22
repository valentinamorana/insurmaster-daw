using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Registro de incidencias (RF-06).
    public enum TipoIncidencia { Seguridad, Integridad, Funcional, Disponibilidad }

    public enum OrigenIncidencia { Automatica, ReportadaPorUsuario }

    public enum EstadoIncidencia { Abierta, EnAnalisis, Resuelta, Cerrada }

    public class Incidencia
    {
        public int Id { get; set; }
        public string Numero { get; set; }                 // INC-yyyyMMdd-nnn
        public TipoIncidencia Tipo { get; set; }
        public OrigenIncidencia Origen { get; set; }
        // Que la genero (Integridad, BloqueoIp, Inyeccion, Restore, ErrorNoControlado,
        // Usuario): junto con el tipo, es la clave para no abrir duplicados.
        public string Fuente { get; set; }
        public SeveridadBitacora Severidad { get; set; }
        public EstadoIncidencia Estado { get; set; }
        public string Titulo { get; set; }                 // clave de traduccion
        public string Descripcion { get; set; }            // cifrada en la base
        public int? ReportadaPor { get; set; }
        public string NombreReportadaPor { get; set; }
        public int? AsignadaA { get; set; }
        public string NombreAsignadaA { get; set; }
        public DateTime FechaDeteccion { get; set; }
        public DateTime FechaUltimoEvento { get; set; }
        public int Ocurrencias { get; set; } = 1;
        public DateTime? FechaResolucion { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string AccionesTomadas { get; set; }
        public int? EventoBitacoraId { get; set; }

        public bool Pendiente => Estado == EstadoIncidencia.Abierta || Estado == EstadoIncidencia.EnAnalisis;

        // Tiempo de resolucion (desde la deteccion), si ya se resolvio.
        public TimeSpan? TiempoResolucion =>
            FechaResolucion.HasValue ? FechaResolucion.Value - FechaDeteccion : (TimeSpan?)null;
    }

    public class IncidenciaHistorial
    {
        public int Id { get; set; }
        public int IncidenciaId { get; set; }
        public DateTime Fecha { get; set; }
        public int? UsuarioId { get; set; }
        public string NombreUsuario { get; set; }
        public EstadoIncidencia? EstadoAnterior { get; set; }
        public EstadoIncidencia EstadoNuevo { get; set; }
        public string Comentario { get; set; }
    }

    public class FiltroIncidencia
    {
        public EstadoIncidencia? Estado { get; set; }
        public TipoIncidencia? Tipo { get; set; }
        public SeveridadBitacora? Severidad { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }       // exclusivo
        public int? ReportadaPor { get; set; }
        public int Maximo { get; set; } = 500;
    }

    // Indicadores del dashboard del webmaster (objetivo de recuperacion de 4 horas).
    public class IndicadoresIncidencias
    {
        public int Abiertas { get; set; }
        public int Resueltas { get; set; }
        public int ResueltasEnObjetivo { get; set; }
        public double? PorcentajeEnObjetivo => Resueltas == 0 ? (double?)null : 100.0 * ResueltasEnObjetivo / Resueltas;
    }
}
