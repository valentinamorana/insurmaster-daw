using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CotizadorSeguros.BO.Documentos;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Historial de cambios campo por campo (M-05). El de un cliente, vehiculo o usuario lo ve
    // quien puede editarlo; el general, solo el webmaster. Lo escribe la DAL en la misma
    // transaccion que el cambio (BaseDAL.ConHistorial).
    public static class BO_HistorialCambios
    {
        public const string Patente = CodigoPatente.Webmaster;
        public const int MaxPorRegistro = 200;
        public const int MaxExportacion = 5000;

        private static readonly DAL_AuditoriaCambio _dal = new DAL_AuditoriaCambio();

        private static readonly Dictionary<string, string> PatentePorTabla = new Dictionary<string, string>
        {
            ["Cliente"] = BO_Cliente.PatenteAbm, ["Vehiculo"] = CodigoPatente.AbmVehiculo, ["Usuario"] = CodigoPatente.AbmUsuario
        };

        public static IReadOnlyList<string> Tablas => HistorialDeCambios.Tablas;

        // Los mas recientes primero.
        public static List<AuditoriaCambio> ListarDe(string tabla, int registroId)
        {
            if (!PatentePorTabla.TryGetValue(tabla, out var patente) || !BO_Usuario.ActorTienePatente(patente))
                BO_Usuario.ExigirPatente(Patente);
            return _dal.ListarDe(tabla, registroId, MaxPorRegistro);
        }

        public static ResultadoCambios Listar(FiltroCambios filtro)
        {
            BO_Usuario.ExigirPatente(Patente);
            Validar(filtro);
            return _dal.Listar(filtro);
        }

        public static Dictionary<int, string> ListarUsuarios()
        {
            BO_Usuario.ExigirPatente(Patente);
            return _dal.ListarUsuarios();
        }

        private static void Validar(FiltroCambios f)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (f.Desde.HasValue && f.Hasta.HasValue && f.Desde > f.Hasta) throw new ExcepcionNegocio(Textos.T("BITACORA_VAL_RANGO"));
            f.TamanioPagina = Math.Max(1, Math.Min(MaxExportacion, f.TamanioPagina));
        }

        // Los del filtro, los mas recientes primero y hasta MaxExportacion. Queda en la
        // bitacora: el historial tiene datos personales.
        public static byte[] ExportarPdf(FiltroCambios filtro)
        {
            BO_Usuario.ExigirPatente(Patente);
            Validar(filtro);
            filtro.Pagina = 1;
            filtro.TamanioPagina = MaxExportacion;
            var r = _dal.Listar(filtro);
            var seccion = new SeccionPdf
            {
                Titulo = r.Total > r.Cambios.Count ? Textos.T("CAMBIOS_PDF_PARCIAL", r.Cambios.Count, r.Total) : Textos.T("CAMBIOS_PDF_TOTAL", r.Total),
                Encabezados = new[] { Textos.T("COL_FECHA"), Textos.T("CAMBIOS_COL_USUARIO"), Textos.T("CAMBIOS_COL_TABLA"), Textos.T("CAMBIOS_COL_REGISTRO"),
                                      Textos.T("CAMBIOS_COL_CAMPO"), Textos.T("CAMBIOS_COL_ANTERIOR"), Textos.T("CAMBIOS_COL_NUEVO") },
                Anchos = new double[] { 95, 85, 85, 50, 130, 160, 0 },
                Derecha = new HashSet<int> { 3 }
            };
            foreach (var c in r.Cambios)
                seccion.Filas.Add(new[] { Textos.FechaHora(c.Fecha), Usuario(c), TablaTexto(c.Tabla), "#" + c.RegistroId, CampoTexto(c), Valor(c, c.ValorAnterior), Valor(c, c.ValorNuevo) });
            var partes = new List<string> { filtro.Tabla == null ? Textos.T("CAMBIOS_LBL_TODAS") : TablaTexto(filtro.Tabla) };
            if (filtro.Desde.HasValue) partes.Add(Textos.T("BITACORA_LBL_DESDE") + " " + Textos.Fecha(filtro.Desde.Value));
            if (filtro.Hasta.HasValue) partes.Add(Textos.T("SEGUSR_LBL_HASTA") + " " + Textos.Fecha(filtro.Hasta.Value));
            var pdf = new GeneradorPdfReporte().Generar(Textos.T("CAMBIOS_TIT"), string.Join(" · ", partes),
                ContextoUsuario.NombreUsuario ?? "", new List<SeccionPdf> { seccion });
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Historial",
                $"Exportación del historial de cambios a PDF: {r.Cambios.Count} cambio(s)");
            return pdf;
        }

        // ---- Como se muestran ----

        public static string Usuario(AuditoriaCambio c) => c.NombreUsuario ?? Textos.T("CAMBIOS_LBL_SISTEMA");

        public static string TablaTexto(string tabla) => SujetoIdioma.Actual.TraducirCodigo("CAMBIOS_TABLA_", tabla);

        // En Configuracion el campo es la clave del parametro, que ya tiene su nombre.
        public static string CampoTexto(AuditoriaCambio c) =>
            SujetoIdioma.Actual.TraducirCodigo(c.Tabla == HistorialDeCambios.Configuracion ? "CONFIG_" : "CAMBIOS_CAMPO_", c.Campo);

        public static string Valor(AuditoriaCambio c, string valor)
        {
            if (string.IsNullOrEmpty(valor)) return "-";
            if (valor == "True") return Textos.T("LBL_SI");
            if (valor == "False") return Textos.T("LBL_NO");
            if (c.Campo.StartsWith("Fecha", StringComparison.Ordinal)
                && DateTime.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
                return Textos.Fecha(f);
            if (Decimales.Contains(c.Campo) && decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
                return Formato.Numero(d, c.Campo == "Multiplicador" ? 4 : 2);
            return valor;
        }

        private static readonly HashSet<string> Decimales = new HashSet<string>
        {
            "ValorMercado", "ValorAsegurado", "PrimaBase", "PorcentajePrima", "MontoFijo", "Franquicia", "LimiteCobertura",
            "SumaAsegurada", "Multiplicador", "Valor", "ValorExtra", "MontoMinimo"
        };
    }
}
