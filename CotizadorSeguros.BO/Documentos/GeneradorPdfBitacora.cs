using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Documentos
{
    // PDF con los eventos de la bitacora de los ultimos N dias. A4 apaisado,
    // multipagina: el encabezado de la tabla se repite en cada hoja y la
    // descripcion se parte en renglones para que entre en su columna.
    public class GeneradorPdfBitacora
    {
        private static readonly XFont FuenteTitulo;
        private static readonly XFont FuenteSubtitulo;
        private static readonly XFont FuenteEncabezado;
        private static readonly XFont FuenteTexto;
        private static readonly XFont FuenteTextoNegrita;
        private static readonly XFont FuenteFooter;

        // Paleta de la app (ver Content/Site.css: --im-acento, --im-grafito).
        private static readonly XColor Acento = XColor.FromArgb(0x8b, 0x1e, 0x2d);
        private static readonly XColor Grafito = XColor.FromArgb(0x22, 0x26, 0x2b);
        private static readonly XColor FilaAlterna = XColor.FromArgb(0xf8, 0xee, 0xf0);
        private static readonly XColor Linea = XColor.FromArgb(0xea, 0xd3, 0xd7);

        private const double Margen = 36;
        private const double AltoRenglon = 10;
        private const double PaddingCelda = 3;

        static GeneradorPdfBitacora()
        {
            if (GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;

            FuenteTitulo       = new XFont("Arial", 16, XFontStyleEx.Bold);
            FuenteSubtitulo    = new XFont("Arial", 9, XFontStyleEx.Regular);
            FuenteEncabezado   = new XFont("Arial", 8, XFontStyleEx.Bold);
            FuenteTexto        = new XFont("Arial", 7.5, XFontStyleEx.Regular);
            FuenteTextoNegrita = new XFont("Arial", 7.5, XFontStyleEx.Bold);
            FuenteFooter       = new XFont("Arial", 7, XFontStyleEx.Italic);
        }

        public byte[] Generar(IList<EventoBitacora> eventos, int dias, DateTime desde, DateTime hasta,
                              string generadoPor, bool truncado)
        {
            if (eventos == null) throw new ArgumentNullException(nameof(eventos));
            var idioma = SujetoIdioma.Actual;

            var doc = new PdfDocument();
            doc.Info.Title = T("BITACORA_PDF_TITULO");
            doc.Info.Author = "InsurMaster";

            var anchos = new double[] { 84, 58, 88, 74, 66, 60, 0 };
            var headers = new[]
            {
                T("COL_FECHA"), T("BITACORA_LBL_SEVERIDAD"), T("BITACORA_COL_TIPO"), T("BITACORA_LBL_MODULO"),
                T("BITACORA_COL_USUARIO"), T("BITACORA_COL_IP"), T("COL_DESCRIPCION")
            };

            PdfPage page = null;
            XGraphics gfx = null;
            double y = 0, anchoUtil = 0, limiteInferior = 0;

            Action nuevaPagina = () =>
            {
                gfx?.Dispose();
                page = doc.AddPage();
                page.Size = PdfSharp.PageSize.A4;
                page.Orientation = PdfSharp.PageOrientation.Landscape;
                gfx = XGraphics.FromPdfPage(page);
                anchoUtil = page.Width.Point - 2 * Margen;
                limiteInferior = page.Height.Point - Margen - 14;
                y = Margen;

                if (doc.PageCount == 1)
                    y = DibujarPortada(gfx, anchoUtil, eventos.Count, dias, desde, hasta, generadoPor, truncado);

                anchos[anchos.Length - 1] = anchoUtil - Suma(anchos, anchos.Length - 1);
                y = DibujarEncabezado(gfx, anchos, headers, y);
            };

            nuevaPagina();

            if (eventos.Count == 0)
            {
                gfx.DrawString(T("BITACORA_VACIO"), FuenteTexto, new XSolidBrush(Grafito), Margen + PaddingCelda, y + 12);
            }

            for (int i = 0; i < eventos.Count; i++)
            {
                var ev = eventos[i];
                var celdas = new[]
                {
                    ev.Fecha.ToString("yyyy/MM/dd HH:mm:ss"),
                    idioma.TraducirEnum(ev.Severidad),
                    idioma.TraducirEnum(ev.TipoEvento),
                    idioma.TraducirCodigo("BITACORA_MOD_", ev.Modulo),
                    ev.NombreUsuario ?? "-",
                    ev.IpAddress ?? "-",
                    ev.Descripcion ?? ""
                };

                var renglones = new List<string>[celdas.Length];
                int maxRenglones = 1;
                for (int c = 0; c < celdas.Length; c++)
                {
                    renglones[c] = Partir(gfx, celdas[c], FuenteTexto, anchos[c] - 2 * PaddingCelda);
                    maxRenglones = Math.Max(maxRenglones, renglones[c].Count);
                }
                double altoFila = maxRenglones * AltoRenglon + 2 * PaddingCelda;

                if (y + altoFila > limiteInferior)
                {
                    nuevaPagina();
                }

                if (i % 2 == 1)
                    gfx.DrawRectangle(new XSolidBrush(FilaAlterna), Margen, y, anchoUtil, altoFila);

                bool grave = ev.Severidad == SeveridadBitacora.Error || ev.Severidad == SeveridadBitacora.Critical;
                double x = Margen;
                for (int c = 0; c < celdas.Length; c++)
                {
                    var esSeveridad = c == 1;
                    var fuente = esSeveridad && grave ? FuenteTextoNegrita : FuenteTexto;
                    var color = esSeveridad && grave ? Acento : Grafito;
                    double yr = y + PaddingCelda + AltoRenglon - 2.5;
                    foreach (var r in renglones[c])
                    {
                        gfx.DrawString(r, fuente, new XSolidBrush(color), x + PaddingCelda, yr);
                        yr += AltoRenglon;
                    }
                    x += anchos[c];
                }
                y += altoFila;
                gfx.DrawLine(new XPen(Linea, 0.5), Margen, y, Margen + anchoUtil, y);
            }

            gfx?.Dispose();

            // Pie con "pagina x de y": recien ahora se sabe el total de paginas.
            var ahora = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            for (int p = 0; p < doc.PageCount; p++)
            {
                var pag = doc.Pages[p];
                using (var g = XGraphics.FromPdfPage(pag, XGraphicsPdfPageOptions.Append))
                {
                    var yPie = pag.Height.Point - Margen + 6;
                    g.DrawString(T("BITACORA_PDF_PIE", ahora), FuenteFooter, XBrushes.Gray, Margen, yPie);
                    var num = T("BITACORA_PDF_PAGINA", p + 1, doc.PageCount);
                    var anchoNum = g.MeasureString(num, FuenteFooter).Width;
                    g.DrawString(num, FuenteFooter, XBrushes.Gray, pag.Width.Point - Margen - anchoNum, yPie);
                }
            }

            using (var ms = new MemoryStream())
            {
                doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        private static double DibujarPortada(XGraphics gfx, double ancho, int cantidad, int dias,
                                             DateTime desde, DateTime hasta, string generadoPor, bool truncado)
        {
            double y = Margen;
            gfx.DrawRectangle(new XSolidBrush(Acento), Margen, y, 4, 34);
            gfx.DrawString("InsurMaster — " + T("BITACORA_PDF_TITULO"), FuenteTitulo, new XSolidBrush(Grafito), Margen + 12, y + 14);
            gfx.DrawString(T("BITACORA_PDF_RANGO", dias, desde.ToString("yyyy/MM/dd"), hasta.ToString("yyyy/MM/dd HH:mm")),
                           FuenteSubtitulo, new XSolidBrush(Grafito), Margen + 12, y + 30);
            y += 48;

            var resumen = T("BITACORA_PDF_TOTAL", cantidad) + "   ·   " +
                          T("BITACORA_PDF_GENERADO", string.IsNullOrEmpty(generadoPor) ? "-" : generadoPor);
            gfx.DrawString(resumen, FuenteSubtitulo, XBrushes.Gray, Margen, y);
            y += 12;

            if (truncado)
            {
                gfx.DrawString(T("BITACORA_PDF_TRUNCADO", cantidad), FuenteTextoNegrita, new XSolidBrush(Acento), Margen, y);
                y += 12;
            }

            gfx.DrawLine(new XPen(Linea, 1), Margen, y, Margen + ancho, y);
            return y + 8;
        }

        private static double DibujarEncabezado(XGraphics gfx, double[] anchos, string[] headers, double y)
        {
            const double alto = 16;
            gfx.DrawRectangle(new XSolidBrush(Acento), Margen, y, Suma(anchos, anchos.Length), alto);
            double x = Margen;
            for (int c = 0; c < headers.Length; c++)
            {
                gfx.DrawString(headers[c], FuenteEncabezado, XBrushes.White, x + PaddingCelda, y + 11);
                x += anchos[c];
            }
            return y + alto;
        }

        // Parte el texto en renglones que entren en "ancho". Una palabra mas larga
        // que la columna (ej. una ruta o un hash) se corta por caracteres.
        private static List<string> Partir(XGraphics gfx, string texto, XFont fuente, double ancho)
        {
            var renglones = new List<string>();
            if (string.IsNullOrEmpty(texto)) { renglones.Add(""); return renglones; }

            foreach (var parrafo in texto.Replace("\r", "").Split('\n'))
            {
                var actual = "";
                foreach (var palabra in parrafo.Split(' '))
                {
                    var candidato = actual.Length == 0 ? palabra : actual + " " + palabra;
                    if (gfx.MeasureString(candidato, fuente).Width <= ancho)
                    {
                        actual = candidato;
                        continue;
                    }
                    if (actual.Length > 0) renglones.Add(actual);
                    actual = palabra;
                    while (actual.Length > 1 && gfx.MeasureString(actual, fuente).Width > ancho)
                    {
                        int n = actual.Length - 1;
                        while (n > 1 && gfx.MeasureString(actual.Substring(0, n), fuente).Width > ancho) n--;
                        renglones.Add(actual.Substring(0, n));
                        actual = actual.Substring(n);
                    }
                }
                renglones.Add(actual);
            }
            return renglones;
        }

        private static double Suma(double[] valores, int hasta)
        {
            double s = 0;
            for (int i = 0; i < hasta; i++) s += valores[i];
            return s;
        }

        private static string T(string clave, params object[] args) => Textos.T(clave, args);
    }
}
