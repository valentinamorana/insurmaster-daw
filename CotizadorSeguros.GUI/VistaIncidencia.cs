using System;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Como se muestran estados, tipos y severidades de las incidencias (RF-06).
    // Lo comparten Incidencias.aspx y ReportarProblema.aspx.
    public static class VistaIncidencia
    {
        public static string EstadoTexto(object estado) =>
            SujetoIdioma.Actual.TraducirCodigo("ESTADOINCIDENCIA_", estado);

        public static string TipoTexto(object tipo) =>
            SujetoIdioma.Actual.TraducirCodigo("TIPOINCIDENCIA_", tipo);

        public static string SeveridadTexto(object severidad) =>
            SujetoIdioma.Actual.TraducirCodigo("SEVERIDADBITACORA_", severidad);

        public static string EstadoCss(object estado) => EstadoVisual.Css(estado);

        // Titulo: las incidencias guardan la clave de traduccion.
        public static string Titulo(object clave) => SujetoIdioma.Actual.Traducir(Convert.ToString(clave));
    }
}
