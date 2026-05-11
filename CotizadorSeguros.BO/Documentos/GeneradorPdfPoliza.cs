using System;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Documentos
{
    public class GeneradorPdfPoliza
    {
        private static readonly XFont FontTitulo;
        private static readonly XFont FontSubtitulo;
        private static readonly XFont FontEtiqueta;
        private static readonly XFont FontTexto;
        private static readonly XFont FontFooter;

        private const double Margen = 40;
        private const double InterLinea = 16;

        static GeneradorPdfPoliza()
        {
            // PDFsharp 6.x en netstandard2.0 necesita un resolver de fuentes; bajo Windows usamos GDI.
            if (GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;

            FontTitulo    = new XFont("Arial", 18, XFontStyleEx.Bold);
            FontSubtitulo = new XFont("Arial", 12, XFontStyleEx.Bold);
            FontEtiqueta  = new XFont("Arial", 10, XFontStyleEx.Bold);
            FontTexto     = new XFont("Arial", 10, XFontStyleEx.Regular);
            FontFooter    = new XFont("Arial", 8, XFontStyleEx.Italic);
        }

        public byte[] Generar(Poliza p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));

            using (var ms = new MemoryStream())
            {
                var doc = new PdfDocument();
                doc.Info.Title = "Poliza " + p.NumeroPoliza;
                doc.Info.Author = "CotizadorSeguros";

                var page = doc.AddPage();
                page.Size = PdfSharp.PageSize.A4;

                double pageWidth  = page.Width.Point;
                double pageHeight = page.Height.Point;

                using (var gfx = XGraphics.FromPdfPage(page))
                {
                    double y = Margen;
                    double x = Margen;
                    double ancho = pageWidth - 2 * Margen;

                    // ===== HEADER =====
                    gfx.DrawString("POLIZA DE SEGURO", FontTitulo, XBrushes.Black, x, y);
                    y += 26;
                    gfx.DrawString("CotizadorSeguros", FontSubtitulo, XBrushes.Gray, x, y);
                    y += 18;
                    gfx.DrawLine(XPens.LightGray, x, y, x + ancho, y);
                    y += 14;

                    // ===== DATOS GENERALES =====
                    DrawLinea(gfx, x, ref y, "Numero de poliza:", p.NumeroPoliza);
                    DrawLinea(gfx, x, ref y, "Estado:", p.Estado.ToString());
                    DrawLinea(gfx, x, ref y, "Fecha emision:", p.FechaCreacion.ToString("dd/MM/yyyy"));
                    DrawLinea(gfx, x, ref y, "Vigencia:", $"{p.FechaInicio:dd/MM/yyyy}  -  {p.FechaFin:dd/MM/yyyy}");
                    DrawLinea(gfx, x, ref y, "Forma de pago:", p.FormaPago);
                    y += 8;

                    // ===== CLIENTE =====
                    gfx.DrawString("ASEGURADO", FontSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Cliente != null)
                    {
                        DrawLinea(gfx, x, ref y, "Nombre:", p.Cliente.NombreCompleto);
                        DrawLinea(gfx, x, ref y, "DNI:", p.Cliente.Dni);
                        DrawLinea(gfx, x, ref y, "Email:", p.Cliente.Email ?? "-");
                        DrawLinea(gfx, x, ref y, "Telefono:", p.Cliente.Telefono ?? "-");
                        DrawLinea(gfx, x, ref y, "Direccion:", p.Cliente.Direccion ?? "-");
                    }
                    y += 8;

                    // ===== PRODUCTO Y COBERTURA =====
                    gfx.DrawString("PRODUCTO Y COBERTURA", FontSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Producto != null)
                    {
                        DrawLinea(gfx, x, ref y, "Producto:", p.Producto.Nombre);
                        DrawLinea(gfx, x, ref y, "Tipo:", p.Producto.TipoSeguro);
                    }
                    if (p.TipoCobertura != null)
                    {
                        DrawLinea(gfx, x, ref y, "Cobertura:", p.TipoCobertura.Nombre);
                        DrawLinea(gfx, x, ref y, "Categoria:", p.TipoCobertura.Tipo.ToString());
                        DrawLinea(gfx, x, ref y, "Suma asegurada:", p.TipoCobertura.SumaAsegurada.ToString("C2"));
                        if (p.TipoCobertura.Franquicia.HasValue)
                            DrawLinea(gfx, x, ref y, "Franquicia:", p.TipoCobertura.Franquicia.Value.ToString("C2"));
                    }
                    y += 12;

                    // ===== VEHICULOS =====
                    gfx.DrawString(p.EsFlota ? "VEHICULOS ASEGURADOS (FLOTA)" : "VEHICULO ASEGURADO",
                                   FontSubtitulo, XBrushes.Black, x, y); y += InterLinea + 4;

                    var anchosCols = new double[] { 80, 220, 60, 80, ancho - 440 };
                    var headers = new[] { "Patente", "Marca / Modelo", "Anio", "Tipo", "Prima" };
                    DrawFila(gfx, x, anchosCols, ref y, headers, FontEtiqueta, XBrushes.White, XBrushes.DarkGray);

                    if (p.Vehiculos != null)
                    {
                        foreach (var pv in p.Vehiculos)
                        {
                            var v = pv.Vehiculo;
                            if (v == null) continue;
                            var bajaTxt = pv.FechaBaja.HasValue ? " (BAJA)" : "";
                            var celdas = new[]
                            {
                                v.Patente + bajaTxt,
                                v.Marca + " " + v.Modelo,
                                v.AnioFabricacion.ToString(),
                                v.TipoVehiculo,
                                pv.PrimaVehiculo.ToString("C2")
                            };
                            DrawFila(gfx, x, anchosCols, ref y, celdas, FontTexto, XBrushes.Black, null);
                        }
                    }

                    y += 18;
                    // ===== TOTAL =====
                    gfx.DrawString("TOTAL", FontSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    DrawLinea(gfx, x, ref y, "Prima total:", p.Prima.ToString("C2"));

                    // ===== FOOTER =====
                    gfx.DrawString(
                        $"Documento generado el {DateTime.Now:dd/MM/yyyy HH:mm} - Poliza {p.NumeroPoliza}",
                        FontFooter, XBrushes.Gray, x, pageHeight - 25);
                }

                doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        private static void DrawLinea(XGraphics gfx, double x, ref double y, string etiqueta, string valor)
        {
            gfx.DrawString(etiqueta, FontEtiqueta, XBrushes.Black, x, y);
            gfx.DrawString(valor ?? "-", FontTexto, XBrushes.Black, x + 130, y);
            y += InterLinea;
        }

        private static void DrawFila(XGraphics gfx, double xInicio, double[] anchos, ref double y,
                                     string[] celdas, XFont font, XBrush brushTexto, XBrush brushFondo)
        {
            const double altoFila = 18;
            if (brushFondo != null)
            {
                double anchoTotal = 0;
                foreach (var a in anchos) anchoTotal += a;
                gfx.DrawRectangle(brushFondo, xInicio, y - 13, anchoTotal, altoFila);
            }
            double x = xInicio;
            for (int i = 0; i < celdas.Length && i < anchos.Length; i++)
            {
                gfx.DrawString(celdas[i] ?? "", font, brushTexto, x + 2, y);
                x += anchos[i];
            }
            y += altoFila;
        }
    }
}
