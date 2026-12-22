using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace CotizadorSeguros.BO.Documentos
{
    // Una tabla de un reporte: titulo, encabezados, anchos (0 = el que sobra) y filas.
    public class SeccionPdf
    {
        public string Titulo { get; set; }
        public string[] Encabezados { get; set; }
        public double[] Anchos { get; set; }
        public List<string[]> Filas { get; set; } = new List<string[]>();
        // Columnas alineadas a la derecha (numeros y montos).
        public HashSet<int> Derecha { get; set; } = new HashSet<int>();
    }

    // PDF de los reportes (RF-08): mismo estilo que los de la bitacora y los intentos
    // (A4 apaisado, bordo y grafito, encabezado repetido en cada hoja, "pagina x de y").
    public class GeneradorPdfReporte
    {
        private static readonly XFont FuenteTitulo, FuenteSubtitulo, FuenteSeccion, FuenteEncabezado, FuenteTexto, FuenteFooter;
        private static readonly XColor Acento = XColor.FromArgb(0x8b, 0x1e, 0x2d);
        private static readonly XColor Grafito = XColor.FromArgb(0x22, 0x26, 0x2b);
        private static readonly XColor FilaAlterna = XColor.FromArgb(0xf8, 0xee, 0xf0);
        private static readonly XColor Linea = XColor.FromArgb(0xea, 0xd3, 0xd7);
        private const double Margen = 36, AltoRenglon = 10, PaddingCelda = 3;

        static GeneradorPdfReporte()
        {
            if (GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            FuenteTitulo = new XFont("Arial", 16, XFontStyleEx.Bold);
            FuenteSubtitulo = new XFont("Arial", 9, XFontStyleEx.Regular);
            FuenteSeccion = new XFont("Arial", 10, XFontStyleEx.Bold);
            FuenteEncabezado = new XFont("Arial", 8, XFontStyleEx.Bold);
            FuenteTexto = new XFont("Arial", 7.5, XFontStyleEx.Regular);
            FuenteFooter = new XFont("Arial", 7, XFontStyleEx.Italic);
        }

        private PdfDocument _doc;
        private XGraphics _gfx;
        private double _y, _anchoUtil, _limiteInferior;

        public byte[] Generar(string titulo, string subtitulo, string generadoPor, IList<SeccionPdf> secciones)
        {
            _doc = new PdfDocument();
            _doc.Info.Title = titulo;
            _doc.Info.Author = "InsurMaster";
            NuevaPagina();

            _gfx.DrawRectangle(new XSolidBrush(Acento), Margen, _y, 4, 34);
            _gfx.DrawString("InsurMaster — " + titulo, FuenteTitulo, new XSolidBrush(Grafito), Margen + 12, _y + 14);
            _gfx.DrawString(subtitulo ?? "", FuenteSubtitulo, new XSolidBrush(Grafito), Margen + 12, _y + 30);
            _y += 48;
            _gfx.DrawString(Textos.T("BITACORA_PDF_GENERADO", string.IsNullOrEmpty(generadoPor) ? "-" : generadoPor),
                FuenteSubtitulo, XBrushes.Gray, Margen, _y);
            _y += 8;
            _gfx.DrawLine(new XPen(Linea, 1), Margen, _y, Margen + _anchoUtil, _y);
            _y += 8;

            foreach (var s in secciones)
            {
                Seccion(s.Titulo);
                Tabla(s);
                _y += 10;
            }

            _gfx?.Dispose();
            var ahora = Textos.FechaHora(DateTime.Now);
            for (int p = 0; p < _doc.PageCount; p++)
            {
                var pag = _doc.Pages[p];
                using (var g = XGraphics.FromPdfPage(pag, XGraphicsPdfPageOptions.Append))
                {
                    var yPie = pag.Height.Point - Margen + 6;
                    g.DrawString(Textos.T("BITACORA_PDF_PIE", ahora), FuenteFooter, XBrushes.Gray, Margen, yPie);
                    var num = Textos.T("BITACORA_PDF_PAGINA", p + 1, _doc.PageCount);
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

        private void Seccion(string titulo)
        {
            if (_y + 40 > _limiteInferior) NuevaPagina();
            _gfx.DrawString(titulo ?? "", FuenteSeccion, new XSolidBrush(Acento), Margen, _y + 10);
            _y += 16;
        }

        private void Tabla(SeccionPdf s)
        {
            var anchos = (double[])s.Anchos.Clone();
            var libre = Array.IndexOf(anchos, 0d);
            if (libre >= 0)
            {
                double resto = 0;
                for (int c = 0; c < anchos.Length; c++) if (c != libre) resto += anchos[c];
                anchos[libre] = Math.Max(40, _anchoUtil - resto);
            }

            Encabezado(anchos, s.Encabezados, s.Derecha);
            if (s.Filas.Count == 0)
            {
                _gfx.DrawString(Textos.T("REPORTES_VACIO"), FuenteTexto, new XSolidBrush(Grafito), Margen + PaddingCelda, _y + 12);
                _y += 18;
                return;
            }
            for (int i = 0; i < s.Filas.Count; i++)
            {
                var celdas = s.Filas[i];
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
                    Encabezado(anchos, s.Encabezados, s.Derecha);
                }
                if (i % 2 == 1) _gfx.DrawRectangle(new XSolidBrush(FilaAlterna), Margen, _y, _anchoUtil, alto);
                double x = Margen;
                for (int c = 0; c < celdas.Length; c++)
                {
                    double yr = _y + PaddingCelda + AltoRenglon - 2.5;
                    foreach (var r in renglones[c])
                    {
                        var xr = s.Derecha.Contains(c) ? x + anchos[c] - PaddingCelda - _gfx.MeasureString(r, FuenteTexto).Width : x + PaddingCelda;
                        _gfx.DrawString(r, FuenteTexto, new XSolidBrush(Grafito), xr, yr);
                        yr += AltoRenglon;
                    }
                    x += anchos[c];
                }
                _y += alto;
                _gfx.DrawLine(new XPen(Linea, 0.5), Margen, _y, Margen + _anchoUtil, _y);
            }
        }

        private void Encabezado(double[] anchos, string[] headers, HashSet<int> derecha)
        {
            const double alto = 16;
            _gfx.DrawRectangle(new XSolidBrush(Acento), Margen, _y, _anchoUtil, alto);
            double x = Margen;
            for (int c = 0; c < headers.Length; c++)
            {
                var xr = derecha.Contains(c) ? x + anchos[c] - PaddingCelda - _gfx.MeasureString(headers[c], FuenteEncabezado).Width : x + PaddingCelda;
                _gfx.DrawString(headers[c], FuenteEncabezado, XBrushes.White, xr, _y + 11);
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
    }
}
