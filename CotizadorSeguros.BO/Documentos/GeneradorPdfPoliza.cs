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
        private static readonly XFont FuenteTitulo;
        private static readonly XFont FuenteSubtitulo;
        private static readonly XFont FuenteEtiqueta;
        private static readonly XFont FuenteTexto;
        private static readonly XFont FuenteFooter;

        private const double Margen = 40;
        private const double InterLinea = 16;

        static GeneradorPdfPoliza()
        {
            // PDFsharp 6.x en netstandard2.0 necesita un resolver de fuentes; bajo Windows usamos GDI.
            if (GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;

            FuenteTitulo    = new XFont("Arial", 18, XFontStyleEx.Bold);
            FuenteSubtitulo = new XFont("Arial", 12, XFontStyleEx.Bold);
            FuenteEtiqueta  = new XFont("Arial", 10, XFontStyleEx.Bold);
            FuenteTexto     = new XFont("Arial", 10, XFontStyleEx.Regular);
            FuenteFooter    = new XFont("Arial", 8, XFontStyleEx.Italic);
        }

        public byte[] Generar(Poliza p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));

            using (var ms = new MemoryStream())
            {
                var doc = new PdfDocument();
                doc.Info.Title = "Poliza " + p.NumeroPoliza;
                doc.Info.Author = "InsurMaster";

                var page = doc.AddPage();
                page.Size = PdfSharp.PageSize.A4;

                double anchoPagina  = page.Width.Point;
                double altoPagina = page.Height.Point;

                using (var gfx = XGraphics.FromPdfPage(page))
                {
                    double y = Margen;
                    double x = Margen;
                    double ancho = anchoPagina - 2 * Margen;

                    // ===== HEADER =====
                    gfx.DrawString("POLIZA DE SEGURO", FuenteTitulo, XBrushes.Black, x, y);
                    y += 26;
                    gfx.DrawString("InsurMaster — Sistema de Gestión Digital de Productos de Seguros", FuenteSubtitulo, XBrushes.Gray, x, y);
                    y += 18;
                    gfx.DrawLine(XPens.LightGray, x, y, x + ancho, y);
                    y += 14;

                    // ===== DATOS GENERALES =====
                    DibujarLinea(gfx, x, ref y, "Numero de poliza:", p.NumeroPoliza);
                    DibujarLinea(gfx, x, ref y, "Estado:", p.Estado.ToString());
                    DibujarLinea(gfx, x, ref y, "Fecha emision:", p.FechaCreacion.ToString("dd/MM/yyyy"));
                    DibujarLinea(gfx, x, ref y, "Vigencia:", $"{p.FechaInicio:dd/MM/yyyy}  -  {p.FechaFin:dd/MM/yyyy}");
                    DibujarLinea(gfx, x, ref y, "Forma de pago:", p.FormaPago);
                    y += 8;

                    // ===== CLIENTE =====
                    gfx.DrawString("ASEGURADO", FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Cliente != null)
                    {
                        DibujarLinea(gfx, x, ref y, "Nombre:", p.Cliente.NombreCompleto);
                        DibujarLinea(gfx, x, ref y, "DNI:", p.Cliente.Dni);
                        DibujarLinea(gfx, x, ref y, "Email:", p.Cliente.Email ?? "-");
                        DibujarLinea(gfx, x, ref y, "Telefono:", p.Cliente.Telefono ?? "-");
                        DibujarLinea(gfx, x, ref y, "Direccion:", p.Cliente.Direccion ?? "-");
                    }
                    y += 8;

                    // ===== PRODUCTO Y COBERTURA =====
                    gfx.DrawString("PRODUCTO Y COBERTURA", FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Producto != null)
                    {
                        DibujarLinea(gfx, x, ref y, "Producto:", p.Producto.Nombre);
                        DibujarLinea(gfx, x, ref y, "Tipo:", p.Producto.TipoSeguro);
                    }
                    if (p.TipoCobertura != null)
                    {
                        DibujarLinea(gfx, x, ref y, "Cobertura:", p.TipoCobertura.Nombre);
                        DibujarLinea(gfx, x, ref y, "Categoria:", p.TipoCobertura.Tipo.ToString());
                        DibujarLinea(gfx, x, ref y, "Suma asegurada:", p.TipoCobertura.SumaAsegurada.ToString("C2"));
                        if (p.TipoCobertura.Franquicia.HasValue)
                            DibujarLinea(gfx, x, ref y, "Franquicia:", p.TipoCobertura.Franquicia.Value.ToString("C2"));
                    }
                    y += 12;

                    // ===== VEHICULOS =====
                    gfx.DrawString(p.EsFlota ? "VEHICULOS ASEGURADOS (FLOTA)" : "VEHICULO ASEGURADO",
                                   FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea + 4;

                    var anchosCols = new double[] { 80, 220, 60, 80, ancho - 440 };
                    var headers = new[] { "Patente", "Marca / Modelo", "Anio", "Tipo", "Prima" };
                    DibujarFila(gfx, x, anchosCols, ref y, headers, FuenteEtiqueta, XBrushes.White, XBrushes.DarkGray);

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
                            DibujarFila(gfx, x, anchosCols, ref y, celdas, FuenteTexto, XBrushes.Black, null);
                        }
                    }

                    y += 18;
                    // ===== TOTAL =====
                    gfx.DrawString("TOTAL", FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    DibujarLinea(gfx, x, ref y, "Prima total:", p.Prima.ToString("C2"));

                    // ===== FOOTER =====
                    gfx.DrawString(
                        $"Documento generado el {DateTime.Now:dd/MM/yyyy HH:mm} - Poliza {p.NumeroPoliza}",
                        FuenteFooter, XBrushes.Gray, x, altoPagina - 25);
                }

                doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        private static void DibujarLinea(XGraphics gfx, double x, ref double y, string etiqueta, string valor)
        {
            gfx.DrawString(etiqueta, FuenteEtiqueta, XBrushes.Black, x, y);
            gfx.DrawString(valor ?? "-", FuenteTexto, XBrushes.Black, x + 130, y);
            y += InterLinea;
        }

        private static void DibujarFila(XGraphics gfx, double xInicio, double[] anchos, ref double y,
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
