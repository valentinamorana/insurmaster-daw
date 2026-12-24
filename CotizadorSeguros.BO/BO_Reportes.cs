using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CotizadorSeguros.BO.Documentos;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public enum TipoReporte { Conversion, Primas, PorVencer, Seguridad, Mora }

    // Reportes de gestion (RF-08).
    //  - Conversion, primas, polizas por vencer y mora: patente VER_REPORTES (Administrador,
    //    Supervisor).
    //  - Seguridad: solo quien gestiona incidencias (GESTIONAR_INCIDENCIAS, Webmaster).
    // Los calculos son funciones puras sobre las filas de la DAL (se prueban con datos
    // conocidos). Exportar deja registro en la bitacora.
    public class BO_Reportes
    {
        public const string PatenteVerReportes = CodigoPatente.VerReportes;
        public const string Modulo = "Reportes";
        public static readonly int[] DiasPorVencer = { 30, 60, 90 };
        public const int MaxDiasRango = 3 * 366;

        private static readonly DAL_Reportes _dal = new DAL_Reportes();

        internal static Func<DateTime> Ahora = () => DateTime.Now;

        // ---- Consultas ----

        public ReporteConversion Conversion(DateTime desde, DateTime hasta)
        {
            BO_Usuario.ExigirPatente(PatenteVerReportes);
            ValidarRango(desde, hasta);
            return CalcularConversion(_dal.Cotizaciones(desde.Date, hasta.Date.AddDays(1)), desde, hasta, Ahora());
        }

        public ReportePrimas Primas(DateTime desde, DateTime hasta)
        {
            BO_Usuario.ExigirPatente(PatenteVerReportes);
            ValidarRango(desde, hasta);
            return CalcularPrimas(_dal.Primas(desde.Date, hasta.Date.AddDays(1)), Textos.T("DASHBOARD_LBL_SIN_ZONA"));
        }

        public List<PolizaPorVencer> PorVencer(int dias)
        {
            BO_Usuario.ExigirPatente(PatenteVerReportes);
            if (!DiasPorVencer.Contains(dias)) throw new ExcepcionNegocio(Textos.T("ERR_REPORTES_DIAS"));
            return _dal.PorVencer(Ahora().Date, dias);
        }

        // Polizas con cuotas vencidas al dia de hoy (M-04).
        public List<PolizaEnMora> Mora()
        {
            BO_Usuario.ExigirPatente(PatenteVerReportes);
            var hoy = BO_Cuota.Hoy();
            return BO_Cuota.AgruparPorPoliza(new DAL_Cuota().ListarVencidas(hoy), hoy);
        }

        public ReporteSeguridad Seguridad(DateTime desde, DateTime hasta)
        {
            BO_Usuario.ExigirPatente(BO_Incidencia.PatenteGestionar);
            ValidarRango(desde, hasta);
            return _dal.Seguridad(desde.Date, hasta.Date.AddDays(1), Ahora(), BO_Usuario.MaxIntentosFallidos);
        }

        public static void ValidarRango(DateTime desde, DateTime hasta)
        {
            if (hasta.Date < desde.Date) throw new ExcepcionNegocio(Textos.T("ERR_REPORTES_RANGO"));
            if ((hasta.Date - desde.Date).TotalDays > MaxDiasRango) throw new ExcepcionNegocio(Textos.T("ERR_REPORTES_RANGO_LARGO", MaxDiasRango / 366));
        }

        // ---- Calculos ----

        // Cotizadas: todas las del periodo. Convertidas: las que pasaron a poliza.
        // Vencidas: las vencidas y las activas con la vigencia pasada (mismo criterio
        // que la grilla de Cotizaciones). Un mes por cada mes del rango, aunque no
        // tenga cotizaciones (para ver la evolucion).
        public static ReporteConversion CalcularConversion(IEnumerable<FilaCotizacionReporte> filas, DateTime desde, DateTime hasta, DateTime hoy)
        {
            var rep = new ReporteConversion();
            var meses = new SortedDictionary<int, FilaConversion>();
            for (var m = new DateTime(desde.Year, desde.Month, 1); m <= hasta.Date; m = m.AddMonths(1))
                meses[m.Year * 100 + m.Month] = new FilaConversion { Anio = m.Year, Mes = m.Month };

            foreach (var f in filas ?? Enumerable.Empty<FilaCotizacionReporte>())
            {
                var clave = f.Fecha.Year * 100 + f.Fecha.Month;
                if (!meses.TryGetValue(clave, out var mes))
                    meses[clave] = mes = new FilaConversion { Anio = f.Fecha.Year, Mes = f.Fecha.Month };
                var convertida = f.Estado == EstadoCotizacion.Convertida;
                var vencida = f.Estado == EstadoCotizacion.Vencida
                              || (f.Estado == EstadoCotizacion.Activa && f.VigenteHasta.Date < hoy.Date);
                foreach (var fila in new[] { mes, rep.Total })
                {
                    fila.Cotizadas++;
                    if (convertida) fila.Convertidas++;
                    if (vencida) fila.Vencidas++;
                }
            }
            rep.PorMes = meses.Values.ToList();
            return rep;
        }

        public static ReportePrimas CalcularPrimas(IEnumerable<FilaPrimaReporte> filas, string sinZona)
        {
            var lista = (filas ?? Enumerable.Empty<FilaPrimaReporte>()).ToList();
            return new ReportePrimas
            {
                Polizas = lista.Count,
                Total = lista.Sum(f => f.Prima),
                PorProducto = Agrupar(lista, f => f.Producto),
                PorCobertura = Agrupar(lista, f => f.Cobertura),
                PorZona = Agrupar(lista, f => string.IsNullOrWhiteSpace(f.Zona) ? sinZona : f.Zona.Trim()),
                PorMes = Agrupar(lista, f => f.Fecha.ToString("yyyy-MM", CultureInfo.InvariantCulture))
                            .OrderBy(g => g.Grupo, StringComparer.Ordinal).ToList()
            };
        }

        // Mayor monto primero; a igual monto, por nombre.
        public static List<GrupoReporte> Agrupar<T>(IEnumerable<T> filas, Func<T, string> grupo) where T : FilaPrimaReporte =>
            filas.GroupBy(f => grupo(f) ?? "-")
                 .Select(g => new GrupoReporte { Grupo = g.Key, Cantidad = g.Count(), Monto = g.Sum(f => f.Prima) })
                 .OrderByDescending(g => g.Monto).ThenBy(g => g.Grupo, StringComparer.CurrentCulture)
                 .ToList();

        // ---- Exportacion ----

        public static string NombreMes(int anio, int mes) =>
            new DateTime(anio, mes, 1).ToString("MMM yyyy", CultureInfo.CurrentCulture);

        public static string NombreMes(string anioMes) =>
            DateTime.TryParseExact(anioMes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? NombreMes(d.Year, d.Month) : anioMes;

        // Las tablas del reporte, como texto (las usan el CSV y el PDF). En el CSV los
        // numeros van sin separador de miles para que Excel los tome como numeros.
        public List<SeccionPdf> Tablas(TipoReporte tipo, DateTime desde, DateTime hasta, int dias, bool paraCsv)
        {
            var cultura = CultureInfo.CurrentCulture;
            string Entero(int n) => paraCsv ? n.ToString(cultura) : n.ToString("N0", cultura);
            string Monto(decimal m) => paraCsv ? m.ToString("0.00", cultura) : m.ToString("C2", cultura);
            string Pct(double? p) => p.HasValue ? p.Value.ToString(paraCsv ? "0.0" : "N1", cultura) + (paraCsv ? "" : " %") : "-";
            var secciones = new List<SeccionPdf>();

            switch (tipo)
            {
                case TipoReporte.Conversion:
                {
                    var r = Conversion(desde, hasta);
                    var s = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_CONVERSION"),
                        Encabezados = new[] { Textos.T("REPORTES_COL_MES"), Textos.T("REPORTES_COL_COTIZADAS"), Textos.T("REPORTES_COL_CONVERTIDAS"),
                                              Textos.T("REPORTES_COL_VENCIDAS"), Textos.T("REPORTES_COL_CONVERSION") },
                        Anchos = new double[] { 0, 120, 120, 120, 120 },
                        Derecha = new HashSet<int> { 1, 2, 3, 4 }
                    };
                    foreach (var m in r.PorMes)
                        s.Filas.Add(new[] { NombreMes(m.Anio, m.Mes), Entero(m.Cotizadas), Entero(m.Convertidas), Entero(m.Vencidas), Pct(m.PorcentajeConversion) });
                    s.Filas.Add(new[] { Textos.T("REPORTES_LBL_TOTAL"), Entero(r.Total.Cotizadas), Entero(r.Total.Convertidas), Entero(r.Total.Vencidas), Pct(r.Total.PorcentajeConversion) });
                    secciones.Add(s);
                    break;
                }
                case TipoReporte.Primas:
                {
                    var r = Primas(desde, hasta);
                    void Grupo(string titulo, string columna, IEnumerable<GrupoReporte> grupos, bool mes)
                    {
                        var s = new SeccionPdf
                        {
                            Titulo = titulo,
                            Encabezados = new[] { columna, Textos.T("REPORTES_COL_POLIZAS"), Textos.T("REPORTES_COL_PRIMA") },
                            Anchos = new double[] { 0, 120, 160 },
                            Derecha = new HashSet<int> { 1, 2 }
                        };
                        foreach (var g in grupos)
                            s.Filas.Add(new[] { mes ? NombreMes(g.Grupo) : g.Grupo, Entero(g.Cantidad), Monto(g.Monto) });
                        s.Filas.Add(new[] { Textos.T("REPORTES_LBL_TOTAL"), Entero(r.Polizas), Monto(r.Total) });
                        secciones.Add(s);
                    }
                    Grupo(Textos.T("REPORTES_TIT_PRIMAS_PRODUCTO"), Textos.T("REPORTES_COL_PRODUCTO"), r.PorProducto, false);
                    Grupo(Textos.T("REPORTES_TIT_PRIMAS_COBERTURA"), Textos.T("REPORTES_COL_COBERTURA"), r.PorCobertura, false);
                    Grupo(Textos.T("REPORTES_TIT_PRIMAS_ZONA"), Textos.T("REPORTES_COL_ZONA"), r.PorZona, false);
                    Grupo(Textos.T("REPORTES_TIT_PRIMAS_MES"), Textos.T("REPORTES_COL_MES"), r.PorMes, true);
                    break;
                }
                case TipoReporte.PorVencer:
                {
                    var s = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_POR_VENCER", dias),
                        Encabezados = new[] { Textos.T("REPORTES_COL_POLIZA"), Textos.T("REPORTES_COL_CLIENTE"), Textos.T("REPORTES_COL_PRODUCTO"),
                                              Textos.T("REPORTES_COL_VENCE"), Textos.T("REPORTES_COL_DIAS"), Textos.T("REPORTES_COL_PRIMA") },
                        Anchos = new double[] { 130, 0, 140, 80, 60, 100 },
                        Derecha = new HashSet<int> { 4, 5 }
                    };
                    foreach (var p in PorVencer(dias))
                        s.Filas.Add(new[] { p.NumeroPoliza, p.Cliente, p.Producto, Textos.Fecha(p.FechaFin), Entero(p.Dias), Monto(p.Prima) });
                    secciones.Add(s);
                    break;
                }
                case TipoReporte.Mora:
                {
                    var s = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_MORA"),
                        Encabezados = new[] { Textos.T("REPORTES_COL_POLIZA"), Textos.T("REPORTES_COL_CLIENTE"), Textos.T("COL_ESTADO"),
                                              Textos.T("REPORTES_COL_CUOTAS"), Textos.T("REPORTES_COL_ATRASO"), Textos.T("REPORTES_COL_ADEUDADO") },
                        Anchos = new double[] { 150, 0, 90, 60, 80, 100 },
                        Derecha = new HashSet<int> { 3, 4, 5 }
                    };
                    var filas = Mora();
                    foreach (var p in filas)
                        s.Filas.Add(new[] { p.NumeroPoliza, p.Cliente, SujetoIdioma.Actual.TraducirEnum(p.Estado), Entero(p.Cuotas), Entero(p.Dias), Monto(p.Importe) });
                    s.Filas.Add(new[] { Textos.T("REPORTES_LBL_TOTAL"), "", "", Entero(filas.Sum(p => p.Cuotas)), "", Monto(filas.Sum(p => p.Importe)) });
                    secciones.Add(s);
                    break;
                }
                case TipoReporte.Seguridad:
                {
                    var r = Seguridad(desde, hasta);
                    var idioma = SujetoIdioma.Actual;
                    var intentos = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_INTENTOS"),
                        Encabezados = new[] { Textos.T("SEGUSR_COL_RESULTADO"), Textos.T("REPORTES_COL_CANTIDAD") },
                        Anchos = new double[] { 0, 140 },
                        Derecha = new HashSet<int> { 1 }
                    };
                    foreach (var g in r.IntentosPorResultado)
                        intentos.Filas.Add(new[] { idioma.TraducirCodigo("MOTIVOINTENTOLOGIN_", g.Grupo), Entero(g.Cantidad) });
                    secciones.Add(intentos);

                    var bloqueos = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_BLOQUEOS"),
                        Encabezados = new[] { Textos.T("REPORTES_COL_INDICADOR"), Textos.T("REPORTES_COL_CANTIDAD") },
                        Anchos = new double[] { 0, 140 },
                        Derecha = new HashSet<int> { 1 }
                    };
                    bloqueos.Filas.Add(new[] { Textos.T("REPORTES_LBL_BLOQUEOS_USUARIO"), Entero(r.BloqueosUsuarioAutomaticos) });
                    bloqueos.Filas.Add(new[] { Textos.T("REPORTES_LBL_USUARIOS_BLOQUEADOS"), Entero(r.UsuariosBloqueadosAhora) });
                    bloqueos.Filas.Add(new[] { Textos.T("REPORTES_LBL_USUARIOS_BLOQUEADOS_MANUAL"), Entero(r.UsuariosBloqueadosManualAhora) });
                    bloqueos.Filas.Add(new[] { Textos.T("REPORTES_LBL_BLOQUEOS_IP"), Entero(r.BloqueosIp) });
                    bloqueos.Filas.Add(new[] { Textos.T("REPORTES_LBL_IPS_BLOQUEADAS"), Entero(r.IpsBloqueadasAhora) });
                    secciones.Add(bloqueos);

                    var incidencias = new SeccionPdf
                    {
                        Titulo = Textos.T("REPORTES_TIT_INCIDENCIAS"),
                        Encabezados = new[] { Textos.T("COL_ESTADO"), Textos.T("REPORTES_COL_CANTIDAD") },
                        Anchos = new double[] { 0, 140 },
                        Derecha = new HashSet<int> { 1 }
                    };
                    foreach (var g in r.IncidenciasPorEstado)
                        incidencias.Filas.Add(new[] { idioma.TraducirCodigo("ESTADOINCIDENCIA_", g.Grupo), Entero(g.Cantidad) });
                    secciones.Add(incidencias);
                    break;
                }
            }
            return secciones;
        }

        public byte[] ExportarCsv(TipoReporte tipo, DateTime desde, DateTime hasta, int dias)
        {
            var filas = new List<IList<string>>();
            foreach (var s in Tablas(tipo, desde, hasta, dias, paraCsv: true))
            {
                if (filas.Count > 0) filas.Add(new string[0]);
                filas.Add(new[] { s.Titulo });
                filas.Add(s.Encabezados);
                filas.AddRange(s.Filas);
            }
            Registrar(tipo, "CSV", desde, hasta, dias);
            return ExportadorCsv.Generar(filas);
        }

        public byte[] ExportarPdf(TipoReporte tipo, DateTime desde, DateTime hasta, int dias)
        {
            var secciones = Tablas(tipo, desde, hasta, dias, paraCsv: false);
            var subtitulo = SinPeriodo(tipo)
                ? Textos.T("REPORTES_PDF_AL", Textos.Fecha(Ahora()))
                : Textos.T("REPORTES_PDF_RANGO", Textos.Fecha(desde), Textos.Fecha(hasta));
            var pdf = new GeneradorPdfReporte().Generar(Textos.T("REPORTES_TIT_" + tipo.ToString().ToUpperInvariant()), subtitulo,
                ContextoUsuario.NombreUsuario, secciones);
            Registrar(tipo, "PDF", desde, hasta, dias);
            return pdf;
        }

        // Los que muestran la situacion de hoy, no la de un periodo.
        private static bool SinPeriodo(TipoReporte tipo) => tipo == TipoReporte.PorVencer || tipo == TipoReporte.Mora;

        private static void Registrar(TipoReporte tipo, string formato, DateTime desde, DateTime hasta, int dias) =>
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, Modulo,
                tipo == TipoReporte.PorVencer ? $"Reporte {tipo} ({dias} días) exportado a {formato}"
                : tipo == TipoReporte.Mora ? $"Reporte {tipo} exportado a {formato}"
                    : $"Reporte {tipo} ({desde:yyyy-MM-dd} a {hasta:yyyy-MM-dd}) exportado a {formato}");
    }
}
