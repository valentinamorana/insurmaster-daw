using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Documentos
{
    // PDF de la consulta de intentos de login (RF-02): portada con el filtro, totales
    // por usuario y el detalle de los intentos. Mismo estilo que GeneradorPdfBitacora
    // (A4 apaisado, encabezado de tabla repetido en cada hoja, pie "pagina x de y").
    public class GeneradorPdfIntentos
    {
        private static readonly XFont FuenteTitulo;
        private static readonly XFont FuenteSubtitulo;
        private static readonly XFont FuenteSeccion;
        private static readonly XFont FuenteEncabezado;
        private static readonly XFont FuenteTexto;
        private static readonly XFont FuenteTextoNegrita;
        private static readonly XFont FuenteFooter;

        private static readonly XColor Acento = XColor.FromArgb(0x8b, 0x1e, 0x2d);
        private static readonly XColor Grafito = XColor.FromArgb(0x22, 0x26, 0x2b);
        private static readonly XColor FilaAlterna = XColor.FromArgb(0xf8, 0xee, 0xf0);
        private static readonly XColor Linea = XColor.FromArgb(0xea, 0xd3, 0xd7);

        private const double Margen = 36;
        private const double AltoRenglon = 10;
        private const double PaddingCelda = 3;

        static GeneradorPdfIntentos()
        {
            if (GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;

            FuenteTitulo       = new XFont("Arial", 16, XFontStyleEx.Bold);
            FuenteSubtitulo    = new XFont("Arial", 9, XFontStyleEx.Regular);
            FuenteSeccion      = new XFont("Arial", 10, XFontStyleEx.Bold);
            FuenteEncabezado   = new XFont("Arial", 8, XFontStyleEx.Bold);
            FuenteTexto        = new XFont("Arial", 7.5, XFontStyleEx.Regular);
            FuenteTextoNegrita = new XFont("Arial", 7.5, XFontStyleEx.Bold);
            FuenteFooter       = new XFont("Arial", 7, XFontStyleEx.Italic);
        }

        private PdfDocument _doc;
        private XGraphics _gfx;
        private double _y, _anchoUtil, _limiteInferior;

        public byte[] Generar(IList<IntentoLogin> intentos, IList<TotalIntentosUsuario> totales,
                              FiltroIntentoLogin filtro, int totalRegistros, string generadoPor)
        {
            if (intentos == null) throw new ArgumentNullException(nameof(intentos));
            if (totales == null) totales = new List<TotalIntentosUsuario>();
            var idioma = SujetoIdioma.Actual;

            _doc = new PdfDocument();
            _doc.Info.Title = T("SEGUSR_PDF_TITULO");
            _doc.Info.Author = "InsurMaster";
            NuevaPagina();
            DibujarPortada(filtro, totalRegistros, intentos.Count, generadoPor);

            // Totales por usuario
            Seccion(T("SEGUSR_TIT_TOTALES"));
            var anchosTot = new double[] { 0, 90, 90, 90, 120 };
            var headersTot = new[] { T("USUARIOS_COL_USUARIO"), T("SEGUSR_COL_TOTAL"), T("SEGUSR_COL_EXITOSOS"),
                                     T("SEGUSR_COL_FALLIDOS"), T("SEGUSR_COL_ULTIMO") };
            var filasTot = new List<string[]>();
            foreach (var t in totales)
                filasTot.Add(new[] { t.UsuarioId.HasValue ? t.Usuario : T("SEGUSR_LBL_NO_USUARIO", t.Usuario),
                                     t.Total.ToString(), t.Exitosos.ToString(), t.Fallidos.ToString(),
                                     t.UltimoIntento.ToString("yyyy/MM/dd HH:mm:ss") });
            Tabla(anchosTot, headersTot, filasTot, null);

            _y += 10;
            Seccion(T("SEGUSR_TAB_INTENTOS"));
            var anchos = new double[] { 90, 100, 100, 60, 0, 90 };
            var headers = new[] { T("COL_FECHA"), T("SEGUSR_COL_NOMBRE_INGRESADO"), T("USUARIOS_COL_USUARIO"),
                                  T("SEGUSR_COL_RESULTADO"), T("SEGUSR_COL_MOTIVO"), T("BITACORA_COL_IP") };
            var filas = new List<string[]>();
            var destacadas = new HashSet<int>();
            for (int i = 0; i < intentos.Count; i++)
            {
                var it = intentos[i];
                if (!it.Exitoso) destacadas.Add(i);
                filas.Add(new[]
                {
                    it.Fecha.ToString("yyyy/MM/dd HH:mm:ss"),
                    it.NombreIngresado ?? "-",
                    it.NombreUsuario ?? "-",
                    T(it.Exitoso ? "SEGUSR_LBL_EXITOSO" : "SEGUSR_LBL_FALLIDO"),
                    MotivoTexto(idioma, it),
                    it.Ip ?? "-"
                });
            }
            Tabla(anchos, headers, filas, destacadas);

            _gfx?.Dispose();
            var ahora = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            for (int p = 0; p < _doc.PageCount; p++)
            {
                var pag = _doc.Pages[p];
                using (var g = XGraphics.FromPdfPage(pag, XGraphicsPdfPageOptions.Append))
                {
                    var yPie = pag.Height.Point - Margen + 6;
                    g.DrawString(T("BITACORA_PDF_PIE", ahora), FuenteFooter, XBrushes.Gray, Margen, yPie);
                    var num = T("BITACORA_PDF_PAGINA", p + 1, _doc.PageCount);
                    var anchoNum = g.MeasureString(num, FuenteFooter).Width;
                    g.DrawString(num, FuenteFooter, XBrushes.Gray, pag.Width.Point - Margen - anchoNum, yPie);
                }
            }

            using (var ms = new MemoryStream())
            {
                _doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        public static string MotivoTexto(SujetoIdioma idioma, IntentoLogin it)
        {
            var texto = idioma.TraducirEnum(it.Motivo);
            return it.NumeroIntento.HasValue ? texto + " (" + T("SEGUSR_LBL_INTENTO_N", it.NumeroIntento.Value) + ")" : texto;
        }

        private void NuevaPagina()
        {
            _gfx?.Dispose();
            var page = _doc.AddPage();
            page.Size = PdfSharp.PageSize.A4;
            page.Orientation = PdfSharp.PageOrientation.Landscape;
            _gfx = XGraphics.FromPdfPage(page);
            _anchoUtil = page.Width.Point - 2 * Margen;
            _limiteInferior = page.Height.Point - Margen - 14;
            _y = Margen;
        }

        private void DibujarPortada(FiltroIntentoLogin filtro, int totalRegistros, int incluidos, string generadoPor)
        {
            _gfx.DrawRectangle(new XSolidBrush(Acento), Margen, _y, 4, 34);
            _gfx.DrawString("InsurMaster — " + T("SEGUSR_PDF_TITULO"), FuenteTitulo, new XSolidBrush(Grafito), Margen + 12, _y + 14);
            var desde = filtro?.Desde?.ToString("yyyy/MM/dd") ?? "-";
            var hasta = filtro?.Hasta?.AddSeconds(-1).ToString("yyyy/MM/dd") ?? "-";
            _gfx.DrawString(T("SEGUSR_PDF_RANGO", desde, hasta), FuenteSubtitulo, new XSolidBrush(Grafito), Margen + 12, _y + 30);
            _y += 48;
            var resumen = T("BITACORA_PDF_TOTAL", totalRegistros) + "   ·   " +
                          T("BITACORA_PDF_GENERADO", string.IsNullOrEmpty(generadoPor) ? "-" : generadoPor);
            _gfx.DrawString(resumen, FuenteSubtitulo, XBrushes.Gray, Margen, _y);
            _y += 12;
            if (incluidos < totalRegistros)
            {
                _gfx.DrawString(T("BITACORA_PDF_TRUNCADO", incluidos), FuenteTextoNegrita, new XSolidBrush(Acento), Margen, _y);
                _y += 12;
            }
            _gfx.DrawLine(new XPen(Linea, 1), Margen, _y, Margen + _anchoUtil, _y);
            _y += 8;
        }

        private void Seccion(string titulo)
        {
            if (_y + 40 > _limiteInferior) NuevaPagina();
            _gfx.DrawString(titulo, FuenteSeccion, new XSolidBrush(Acento), Margen, _y + 10);
            _y += 16;
        }

        // Una columna con ancho 0 toma el espacio que sobra.
        private void Tabla(double[] anchos, string[] headers, IList<string[]> filas, ISet<int> destacadas)
        {
            var libre = Array.IndexOf(anchos, 0d);
            if (libre >= 0)
            {
                double resto = 0;
                for (int c = 0; c < anchos.Length; c++) if (c != libre) resto += anchos[c];
                anchos[libre] = _anchoUtil - resto;
            }

            Encabezado(anchos, headers);
            if (filas.Count == 0)
            {
                _gfx.DrawString(T("SEGUSR_INTENTOS_VACIO"), FuenteTexto, new XSolidBrush(Grafito), Margen + PaddingCelda, _y + 12);
                _y += 18;
                return;
            }

            for (int i = 0; i < filas.Count; i++)
            {
                var celdas = filas[i];
                var renglones = new List<string>[celdas.Length];
                int max = 1;
                for (int c = 0; c < celdas.Length; c++)
                {
                    renglones[c] = Partir(celdas[c], FuenteTexto, anchos[c] - 2 * PaddingCelda);
                    max = Math.Max(max, renglones[c].Count);
                }
                double alto = max * AltoRenglon + 2 * PaddingCelda;
                if (_y + alto > _limiteInferior)
                {
                    NuevaPagina();
                    Encabezado(anchos, headers);
                }
                if (i % 2 == 1) _gfx.DrawRectangle(new XSolidBrush(FilaAlterna), Margen, _y, _anchoUtil, alto);

                var destacada = destacadas != null && destacadas.Contains(i);
                double x = Margen;
                for (int c = 0; c < celdas.Length; c++)
                {
                    var resultado = destacadas != null && c == 3;
                    var fuente = resultado && destacada ? FuenteTextoNegrita : FuenteTexto;
                    var color = resultado && destacada ? Acento : Grafito;
                    double yr = _y + PaddingCelda + AltoRenglon - 2.5;
                    foreach (var r in renglones[c])
                    {
                        _gfx.DrawString(r, fuente, new XSolidBrush(color), x + PaddingCelda, yr);
                        yr += AltoRenglon;
                    }
                    x += anchos[c];
                }
                _y += alto;
                _gfx.DrawLine(new XPen(Linea, 0.5), Margen, _y, Margen + _anchoUtil, _y);
            }
        }

        private void Encabezado(double[] anchos, string[] headers)
        {
            const double alto = 16;
            _gfx.DrawRectangle(new XSolidBrush(Acento), Margen, _y, _anchoUtil, alto);
            double x = Margen;
            for (int c = 0; c < headers.Length; c++)
            {
                _gfx.DrawString(headers[c], FuenteEncabezado, XBrushes.White, x + PaddingCelda, _y + 11);
                x += anchos[c];
            }
            _y += alto;
        }

        private List<string> Partir(string texto, XFont fuente, double ancho)
        {
            var renglones = new List<string>();
            if (string.IsNullOrEmpty(texto)) { renglones.Add(""); return renglones; }
            foreach (var parrafo in texto.Replace("\r", "").Split('\n'))
            {
                var actual = "";
                foreach (var palabra in parrafo.Split(' '))
                {
                    var candidato = actual.Length == 0 ? palabra : actual + " " + palabra;
                    if (_gfx.MeasureString(candidato, fuente).Width <= ancho) { actual = candidato; continue; }
                    if (actual.Length > 0) renglones.Add(actual);
                    actual = palabra;
                    while (actual.Length > 1 && _gfx.MeasureString(actual, fuente).Width > ancho)
                    {
                        int n = actual.Length - 1;
                        while (n > 1 && _gfx.MeasureString(actual.Substring(0, n), fuente).Width > ancho) n--;
                        renglones.Add(actual.Substring(0, n));
                        actual = actual.Substring(n);
                    }
                }
                renglones.Add(actual);
            }
            return renglones;
        }

        private static string T(string clave, params object[] args) => Textos.T(clave, args);
    }
}
