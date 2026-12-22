using System;
using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Reportes de gestion (RF-08). Las filas "crudas" salen de la DAL; los totales y
    // porcentajes los calcula BO_Reportes (se prueban con datos conocidos).

    public class FilaCotizacionReporte
    {
        public DateTime Fecha { get; set; }
        public EstadoCotizacion Estado { get; set; }
        public DateTime VigenteHasta { get; set; }
    }

    public class FilaConversion
    {
        public int Anio { get; set; }
        public int Mes { get; set; }            // 0 = total del periodo
        public int Cotizadas { get; set; }
        public int Convertidas { get; set; }
        public int Vencidas { get; set; }
        public double? PorcentajeConversion => Cotizadas == 0 ? (double?)null : 100.0 * Convertidas / Cotizadas;
    }

    public class ReporteConversion
    {
        public FilaConversion Total { get; set; } = new FilaConversion();
        public List<FilaConversion> PorMes { get; set; } = new List<FilaConversion>();
    }

    public class FilaPrimaReporte
    {
        public DateTime Fecha { get; set; }
        public string Producto { get; set; }
        public string Cobertura { get; set; }
        public string Zona { get; set; }
        public decimal Prima { get; set; }
    }

    public class GrupoReporte
    {
        public string Grupo { get; set; }
        public int Cantidad { get; set; }
        public decimal Monto { get; set; }
    }

    public class ReportePrimas
    {
        public List<GrupoReporte> PorProducto { get; set; } = new List<GrupoReporte>();
        public List<GrupoReporte> PorCobertura { get; set; } = new List<GrupoReporte>();
        public List<GrupoReporte> PorZona { get; set; } = new List<GrupoReporte>();
        public List<GrupoReporte> PorMes { get; set; } = new List<GrupoReporte>();   // Grupo = "yyyy-MM"
        public int Polizas { get; set; }
        public decimal Total { get; set; }
    }

    public class PolizaPorVencer
    {
        public int Id { get; set; }
        public string NumeroPoliza { get; set; }
        public string Cliente { get; set; }
        public string Producto { get; set; }
        public DateTime FechaFin { get; set; }
        public int Dias { get; set; }
        public decimal Prima { get; set; }
    }

    public class ReporteSeguridad
    {
        public List<GrupoReporte> IntentosPorResultado { get; set; } = new List<GrupoReporte>();   // Grupo = MotivoIntentoLogin
        public int BloqueosUsuarioAutomaticos { get; set; }   // en el periodo
        public int UsuariosBloqueadosAhora { get; set; }
        public int UsuariosBloqueadosManualAhora { get; set; }
        public int BloqueosIp { get; set; }                   // en el periodo
        public int IpsBloqueadasAhora { get; set; }
        public List<GrupoReporte> IncidenciasPorEstado { get; set; } = new List<GrupoReporte>();  // Grupo = EstadoIncidencia
    }
}
