using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Default : PaginaTraducible
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                DenegarAcceso("Login.aspx");
                return;
            }

            BtnRestablecer.OnClientClick = "return confirm('" + System.Web.HttpUtility.JavaScriptStringEncode(T("DASHBOARD_CONFIRMAR_ACEPTAR")) + "');";

            // Cuando el admin carga el Dashboard se refresca la verificacion de
            // integridad (si la ultima tiene mas de VigenciaVerificacion): detecta
            // tampering en vivo sin reiniciar la app.
            if (UsuarioTienePatente("VER_BITACORA") || UsuarioTienePatente("WEBMASTER"))
            {
                VerificadorIntegridad.VerificarEnSegundoPlanoSiVencida();
            }

            CargarIndicadores();
            CargarActividad();
            CargarGraficos();
        }

        // ---- Graficos (SVG armado en el servidor, sin librerias) ----
        // Colores validados con el validador de paletas (banda de luminosidad,
        // separacion para daltonismo y contraste contra la superficie): el bordo de
        // la marca (#8b1e2d) es demasiado oscuro para una serie, se usa un paso mas
        // claro de la misma familia.
        private const string ColorCotizaciones = "#b0303f";
        private const string ColorPolizas = "#2a78d6";
        private const string ColorGrilla = "#e9ecef";
        private const string ColorTextoEje = "#6c757d";
        private const int MesesGrafico = 6;

        protected sealed class FilaMes { public string Mes; public int Cotizaciones; public int Polizas; }
        protected sealed class FilaZona { public string Zona; public int Clientes; }

        protected bool MuestraCotizaciones { get; private set; }
        protected bool MuestraPolizas { get; private set; }
        protected List<FilaMes> PorMes { get; } = new List<FilaMes>();
        protected List<FilaZona> PorZona { get; } = new List<FilaZona>();
        protected string SvgPorMes { get; private set; } = "";
        protected string SvgPorZona { get; private set; } = "";

        private void CargarGraficos()
        {
            MuestraCotizaciones = UsuarioTienePatente("COTIZAR");
            MuestraPolizas = UsuarioTienePatente("EMITIR_POLIZA") || UsuarioTienePatente("ENDOSAR_POLIZA");
            try
            {
                if (MuestraCotizaciones || MuestraPolizas)
                {
                    var desde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(MesesGrafico - 1));
                    var cot = MuestraCotizaciones
                        ? new BO_Cotizacion().ListarSinRelaciones().Where(c => c.Fecha >= desde).Select(c => c.Fecha).ToList()
                        : new List<DateTime>();
                    var pol = MuestraPolizas
                        ? new BO_Poliza().ListarSinRelaciones().Where(p => p.FechaCreacion >= desde).Select(p => p.FechaCreacion).ToList()
                        : new List<DateTime>();
                    var cultura = System.Globalization.CultureInfo.GetCultureInfo(CodigoIdioma == "en" ? "en-US" : "es-AR");
                    for (var i = 0; i < MesesGrafico; i++)
                    {
                        var mes = desde.AddMonths(i);
                        PorMes.Add(new FilaMes
                        {
                            Mes = cultura.DateTimeFormat.GetAbbreviatedMonthName(mes.Month).TrimEnd('.') + " " + mes.ToString("yy"),
                            Cotizaciones = cot.Count(f => f.Year == mes.Year && f.Month == mes.Month),
                            Polizas = pol.Count(f => f.Year == mes.Year && f.Month == mes.Month)
                        });
                    }
                    SvgPorMes = GraficoPorMes();
                }

                if (UsuarioTienePatente("ABM_CLIENTE"))
                {
                    foreach (var kv in new BO_Cliente().ConteoPorZona().OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key))
                        PorZona.Add(new FilaZona { Zona = kv.Key == "(sin asignar)" ? T("DASHBOARD_LBL_SIN_ZONA") : kv.Key, Clientes = kv.Value });
                    if (PorZona.Count > 0) SvgPorZona = GraficoPorZona();
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Dashboard] graficos: " + ex.Message); }
        }

        // Maximo "redondo" del eje y sus marcas (0, 2, 4...; 0, 5, 10...).
        private static (int maximo, int paso) Escala(int valorMaximo)
        {
            if (valorMaximo <= 0) return (4, 1);
            foreach (var paso in new[] { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 5000 })
                if (valorMaximo <= paso * 4) return ((int)Math.Ceiling(valorMaximo / (double)paso) * paso, paso);
            var p = (int)Math.Pow(10, Math.Ceiling(Math.Log10(valorMaximo / 4.0)));
            return ((int)Math.Ceiling(valorMaximo / (double)p) * p, p);
        }

        private static string Num(double v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        private static string Html(string s) => System.Web.HttpUtility.HtmlEncode(s);

        // Barra con el extremo de datos redondeado (4px) y la base recta.
        private static string Barra(double x, double y, double ancho, double alto, bool vertical)
        {
            if (alto <= 0) return "";
            var r = Math.Min(4, Math.Min(ancho, alto) / 2);
            if (vertical)
                return $"M{Num(x)},{Num(y + alto)} V{Num(y + r)} Q{Num(x)},{Num(y)} {Num(x + r)},{Num(y)} H{Num(x + ancho - r)} " +
                       $"Q{Num(x + ancho)},{Num(y)} {Num(x + ancho)},{Num(y + r)} V{Num(y + alto)} Z";
            // horizontal: (x,y) arriba a la izquierda, 'alto' es el largo de la barra
            return $"M{Num(x)},{Num(y)} H{Num(x + alto - r)} Q{Num(x + alto)},{Num(y)} {Num(x + alto)},{Num(y + r)} " +
                   $"V{Num(y + ancho - r)} Q{Num(x + alto)},{Num(y + ancho)} {Num(x + alto - r)},{Num(y + ancho)} H{Num(x)} Z";
        }

        private string GraficoPorMes()
        {
            const double W = 560, H = 230, izq = 34, der = 8, arriba = 12, abajo = 26;
            double plotW = W - izq - der, plotH = H - arriba - abajo;
            var series = new List<(string nombre, string color, Func<FilaMes, int> valor)>();
            if (MuestraCotizaciones) series.Add((T("MENU_COTIZACIONES"), ColorCotizaciones, f => f.Cotizaciones));
            if (MuestraPolizas) series.Add((T("DASHBOARD_LBL_POLIZAS_EMITIDAS"), ColorPolizas, f => f.Polizas));
            var (max, paso) = Escala(PorMes.Max(f => series.Max(s => s.valor(f))));
            var sb = new System.Text.StringBuilder();
            sb.Append($"<svg class=\"grafico\" viewBox=\"0 0 {Num(W)} {Num(H)}\" role=\"img\" aria-labelledby=\"tituloGraficoMes\">");
            // Grilla y eje Y (hairline, recesiva)
            for (var v = 0; v <= max; v += paso)
            {
                var y = arriba + plotH - plotH * v / max;
                sb.Append($"<line x1=\"{Num(izq)}\" x2=\"{Num(W - der)}\" y1=\"{Num(y)}\" y2=\"{Num(y)}\" stroke=\"{ColorGrilla}\" stroke-width=\"1\"/>");
                sb.Append($"<text x=\"{Num(izq - 6)}\" y=\"{Num(y + 4)}\" text-anchor=\"end\" class=\"grafico-eje\">{v}</text>");
            }
            var banda = plotW / PorMes.Count;
            const double anchoBarra = 22, separacion = 2;
            var anchoGrupo = series.Count * anchoBarra + (series.Count - 1) * separacion;
            for (var i = 0; i < PorMes.Count; i++)
            {
                var f = PorMes[i];
                var x0 = izq + banda * i + (banda - anchoGrupo) / 2;
                var detalle = string.Join(" · ", series.Select(s => s.nombre + ": " + s.valor(f)));
                sb.Append("<g class=\"grafico-grupo\">");
                // Area de hover: toda la banda del mes (mas grande que las barras)
                sb.Append($"<rect x=\"{Num(izq + banda * i)}\" y=\"{Num(arriba)}\" width=\"{Num(banda)}\" height=\"{Num(plotH)}\" class=\"grafico-hover\"><title>{Html(f.Mes + " — " + detalle)}</title></rect>");
                for (var s = 0; s < series.Count; s++)
                {
                    var valor = series[s].valor(f);
                    var alto = plotH * valor / max;
                    var x = x0 + s * (anchoBarra + separacion);
                    sb.Append($"<path d=\"{Barra(x, arriba + plotH - alto, anchoBarra, alto, true)}\" fill=\"{series[s].color}\" pointer-events=\"none\"/>");
                }
                sb.Append("</g>");
                sb.Append($"<text x=\"{Num(izq + banda * i + banda / 2)}\" y=\"{Num(H - 8)}\" text-anchor=\"middle\" class=\"grafico-eje\">{Html(f.Mes)}</text>");
            }
            sb.Append($"<line x1=\"{Num(izq)}\" x2=\"{Num(W - der)}\" y1=\"{Num(arriba + plotH)}\" y2=\"{Num(arriba + plotH)}\" stroke=\"#ced4da\" stroke-width=\"1\"/>");
            sb.Append("</svg>");
            // Leyenda (siempre con 2 series; el texto va en color de texto, la muestra lleva el color)
            if (series.Count > 1)
            {
                sb.Append("<div class=\"grafico-leyenda\">");
                foreach (var s in series)
                    sb.Append($"<span><span class=\"grafico-muestra\" style=\"background:{s.color}\"></span>{Html(s.nombre)}</span>");
                sb.Append("</div>");
            }
            return sb.ToString();
        }

        private string GraficoPorZona()
        {
            // Mas angosto que el de meses: la columna es mas chica y asi el texto queda legible.
            const double W = 360, izq = 78, der = 34, filaAlto = 34, anchoBarra = 18, arriba = 4;
            var H = arriba + PorZona.Count * filaAlto + 4;
            var plotW = W - izq - der;
            var max = Math.Max(1, PorZona.Max(z => z.Clientes));
            var sb = new System.Text.StringBuilder();
            sb.Append($"<svg class=\"grafico\" viewBox=\"0 0 {Num(W)} {Num(H)}\" role=\"img\" aria-labelledby=\"tituloGraficoZona\">");
            sb.Append($"<line x1=\"{Num(izq)}\" x2=\"{Num(izq)}\" y1=\"{Num(arriba)}\" y2=\"{Num(H - 4)}\" stroke=\"#ced4da\" stroke-width=\"1\"/>");
            for (var i = 0; i < PorZona.Count; i++)
            {
                var z = PorZona[i];
                var y = arriba + i * filaAlto + (filaAlto - anchoBarra) / 2;
                var largo = plotW * z.Clientes / max;
                sb.Append("<g class=\"grafico-grupo\">");
                sb.Append($"<rect x=\"0\" y=\"{Num(arriba + i * filaAlto)}\" width=\"{Num(W)}\" height=\"{Num(filaAlto)}\" class=\"grafico-hover\"><title>{Html(z.Zona + ": " + z.Clientes)}</title></rect>");
                sb.Append($"<text x=\"{Num(izq - 8)}\" y=\"{Num(y + anchoBarra / 2 + 4)}\" text-anchor=\"end\" class=\"grafico-etiqueta\">{Html(z.Zona)}</text>");
                sb.Append($"<path d=\"{Barra(izq + 1, y, anchoBarra, largo, false)}\" fill=\"{ColorCotizaciones}\" pointer-events=\"none\"/>");
                sb.Append($"<text x=\"{Num(izq + 1 + largo + 6)}\" y=\"{Num(y + anchoBarra / 2 + 4)}\" class=\"grafico-valor\">{z.Clientes}</text>");
                sb.Append("</g>");
            }
            sb.Append("</svg>");
            return sb.ToString();
        }

        // ---- Indicadores (cada uno solo para quien tiene acceso a ese modulo) ----

        protected sealed class Indicador
        {
            public string Icono { get; set; }
            public string Valor { get; set; }
            public string Titulo { get; set; }
            public string Url { get; set; }
        }

        protected List<Indicador> Indicadores { get; } = new List<Indicador>();

        private void CargarIndicadores()
        {
            // Un indicador que falla (base lenta, permisos) no tumba el dashboard.
            void Agregar(string icono, string clave, string url, Func<string> valor)
            {
                try { Indicadores.Add(new Indicador { Icono = icono, Titulo = T(clave), Url = url, Valor = valor() }); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Dashboard] " + clave + ": " + ex.Message); }
            }

            if (UsuarioTienePatente("ABM_CLIENTE"))
                Agregar("clientes", "DASHBOARD_KPI_CLIENTES", "Clientes.aspx",
                    () => new BO_Cliente().Listar().Count.ToString("N0"));

            if (UsuarioTienePatente("COTIZAR"))
                Agregar("cotizaciones", "DASHBOARD_KPI_COTIZACIONES", "Cotizaciones.aspx",
                    () => new BO_Cotizacion().ListarSinRelaciones()
                        .Count(c => c.Activo && c.Estado == EstadoCotizacion.Activa && c.VigenteHasta.Date >= DateTime.Today)
                        .ToString("N0"));

            if (UsuarioTienePatente("EMITIR_POLIZA") || UsuarioTienePatente("ENDOSAR_POLIZA"))
            {
                List<Poliza> vigentes = null;
                List<Poliza> Vigentes() => vigentes ?? (vigentes = new BO_Poliza().ListarSinRelaciones()
                    .Where(p => p.Activo && BO_Poliza.EstadoEfectivo(p) == EstadoPoliza.Vigente).ToList());
                Agregar("polizas", "DASHBOARD_KPI_POLIZAS", "Polizas.aspx", () => Vigentes().Count.ToString("N0"));
                Agregar("prima", "DASHBOARD_KPI_PRIMA", "Polizas.aspx", () => Vigentes().Sum(p => p.Prima).ToString("C0"));
            }

            if (UsuarioTienePatente("WEBMASTER"))
                Agregar("backup", "DASHBOARD_KPI_BACKUP", "BackupRestore.aspx", () =>
                {
                    var ultimo = new BO_Backup().UltimoBackup();
                    return ultimo.HasValue ? BO_Backup.HaceCuanto(ultimo.Value) : "-";
                });
        }

        // ---- Actividad reciente (bitacora) ----

        protected List<EventoBitacora> Actividad { get; private set; } = new List<EventoBitacora>();

        private void CargarActividad()
        {
            if (!UsuarioTienePatente("VER_BITACORA")) return;
            try { Actividad = BO_Bitacora.Listar(new FiltroBitacora { TamanioPagina = 6 }).Eventos; }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Dashboard] actividad: " + ex.Message); }
        }

        // Iconos de linea (trazo, sin relleno) para tarjetas e indicadores.
        private static readonly Dictionary<string, string> Iconos = new Dictionary<string, string>
        {
            ["clientes"] = "<path d=\"M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2\"/><circle cx=\"9\" cy=\"7\" r=\"4\"/><path d=\"M23 21v-2a4 4 0 0 0-3-3.87\"/><path d=\"M16 3.13a4 4 0 0 1 0 7.75\"/>",
            ["cotizaciones"] = "<path d=\"M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z\"/><polyline points=\"14 2 14 8 20 8\"/><line x1=\"16\" y1=\"13\" x2=\"8\" y2=\"13\"/><line x1=\"16\" y1=\"17\" x2=\"8\" y2=\"17\"/>",
            ["polizas"] = "<path d=\"M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z\"/><polyline points=\"9 12 11 14 15 10\"/>",
            ["prima"] = "<line x1=\"12\" y1=\"1\" x2=\"12\" y2=\"23\"/><path d=\"M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6\"/>",
            ["backup"] = "<ellipse cx=\"12\" cy=\"5\" rx=\"9\" ry=\"3\"/><path d=\"M21 12c0 1.66-4 3-9 3s-9-1.34-9-3\"/><path d=\"M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5\"/>",
            ["productos"] = "<path d=\"M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z\"/><polyline points=\"3.27 6.96 12 12.01 20.73 6.96\"/><line x1=\"12\" y1=\"22.08\" x2=\"12\" y2=\"12\"/>",
            ["coberturas"] = "<polygon points=\"12 2 2 7 12 12 22 7 12 2\"/><polyline points=\"2 17 12 22 22 17\"/><polyline points=\"2 12 12 17 22 12\"/>",
            ["factores"] = "<line x1=\"4\" y1=\"21\" x2=\"4\" y2=\"14\"/><line x1=\"4\" y1=\"10\" x2=\"4\" y2=\"3\"/><line x1=\"12\" y1=\"21\" x2=\"12\" y2=\"12\"/><line x1=\"12\" y1=\"8\" x2=\"12\" y2=\"3\"/><line x1=\"20\" y1=\"21\" x2=\"20\" y2=\"16\"/><line x1=\"20\" y1=\"12\" x2=\"20\" y2=\"3\"/><line x1=\"1\" y1=\"14\" x2=\"7\" y2=\"14\"/><line x1=\"9\" y1=\"8\" x2=\"15\" y2=\"8\"/><line x1=\"17\" y1=\"16\" x2=\"23\" y2=\"16\"/>",
            ["descuentos"] = "<line x1=\"19\" y1=\"5\" x2=\"5\" y2=\"19\"/><circle cx=\"6.5\" cy=\"6.5\" r=\"2.5\"/><circle cx=\"17.5\" cy=\"17.5\" r=\"2.5\"/>",
            ["usuarios"] = "<path d=\"M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2\"/><circle cx=\"8.5\" cy=\"7\" r=\"4\"/><polyline points=\"17 11 19 13 23 9\"/>",
            ["bitacora"] = "<polyline points=\"22 12 18 12 15 21 9 3 6 12 2 12\"/>",
            ["idiomas"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"/><line x1=\"2\" y1=\"12\" x2=\"22\" y2=\"12\"/><path d=\"M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z\"/>",
            ["reloj"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"/><polyline points=\"12 6 12 12 16 14\"/>"
        };

        protected static string Icono(string nombre, int tamanio = 24) =>
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{tamanio}\" height=\"{tamanio}\" viewBox=\"0 0 24 24\" fill=\"none\" " +
            "stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">" +
            (Iconos.TryGetValue(nombre, out var trazo) ? trazo : "") + "</svg>";

        // ---- Accesos rapidos (catalogos y administracion, segun permisos) ----

        protected sealed class Acceso
        {
            public string Icono { get; set; }
            public string Titulo { get; set; }
            public string Url { get; set; }
        }

        protected List<Acceso> Accesos()
        {
            var lista = new List<Acceso>();
            void Si(string patente, string icono, string clave, string url)
            {
                if (UsuarioTienePatente(patente)) lista.Add(new Acceso { Icono = icono, Titulo = T(clave), Url = url });
            }
            Si("ABM_PRODUCTO", "productos", "MENU_PRODUCTOS", "Productos.aspx");
            Si("ABM_COBERTURA", "coberturas", "MENU_COBERTURAS", "Coberturas.aspx");
            Si("ABM_FACTOR", "factores", "MENU_FACTORES", "FactoresRiesgo.aspx");
            Si("ABM_DESCUENTO", "descuentos", "MENU_DESCUENTOS", "Descuentos.aspx");
            Si("ABM_USUARIO", "usuarios", "MENU_USUARIOS", "Usuarios.aspx");
            Si("ABM_IDIOMA", "idiomas", "MENU_IDIOMAS", "Idiomas.aspx");
            Si("VER_BITACORA", "bitacora", "MENU_BITACORA", "Bitacora.aspx");
            Si("WEBMASTER", "backup", "MENU_BACKUP", "BackupRestore.aspx");
            return lista;
        }

        protected void BtnRestablecer_Click(object sender, EventArgs e)
        {
            if (!UsuarioTienePatente("WEBMASTER")) return;  // doble check defensivo
            VerificadorIntegridad.RecalcularTodo();
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                "Webmaster reseteo baseline de DVH/DVV. Los datos actuales quedan como referencia.",
                SeveridadBitacora.Warning);
            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);

        // Resultado del backup automatico del login: se muestra una sola vez.
        private const string ClaveAvisoBackup = "AvisoBackup";
        private const string ClaveAvisoBackupCss = "AvisoBackupCss";

        public static void AvisarBackup(string texto, string css)
        {
            var sesion = System.Web.HttpContext.Current?.Session;
            if (sesion == null) return;
            sesion[ClaveAvisoBackup] = texto;
            sesion[ClaveAvisoBackupCss] = css;
        }

        protected string AvisoBackup { get; private set; }
        protected string AvisoBackupCss { get; private set; }

        protected override void OnLoad(EventArgs e)
        {
            AvisoBackup = Session[ClaveAvisoBackup] as string;
            AvisoBackupCss = Session[ClaveAvisoBackupCss] as string ?? "alert-info";
            Session.Remove(ClaveAvisoBackup);
            Session.Remove(ClaveAvisoBackupCss);
            base.OnLoad(e);
        }
    }
}
