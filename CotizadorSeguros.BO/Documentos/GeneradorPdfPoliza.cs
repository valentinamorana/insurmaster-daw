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
            // Etiquetas y valores de catalogo salen en el idioma de quien descarga.
            var idioma = SujetoIdioma.Actual;

            using (var ms = new MemoryStream())
            {
                var doc = new PdfDocument();
                doc.Info.Title = T("PDF_TITULO_DOC", p.NumeroPoliza);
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
                    gfx.DrawString(T("PDF_TITULO"), FuenteTitulo, XBrushes.Black, x, y);
                    y += 26;
                    gfx.DrawString(T("PDF_ENCABEZADO"), FuenteSubtitulo, XBrushes.Gray, x, y);
                    y += 18;
                    gfx.DrawLine(XPens.LightGray, x, y, x + ancho, y);
                    y += 14;

                    // ===== DATOS GENERALES =====
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_NUMERO"), p.NumeroPoliza);
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_ESTADO"), idioma.TraducirEnum(p.Estado));
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_FECHA_EMISION"), p.FechaCreacion.ToString("dd/MM/yyyy"));
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_VIGENCIA"), $"{p.FechaInicio:dd/MM/yyyy}  -  {p.FechaFin:dd/MM/yyyy}");
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_FORMA_PAGO"), idioma.TraducirCodigo("FORMAPAGO_", p.FormaPago));
                    y += 8;

                    // ===== CLIENTE =====
                    gfx.DrawString(T("PDF_SEC_ASEGURADO"), FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Cliente != null)
                    {
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_NOMBRE"), p.Cliente.NombreCompleto);
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_DNI"), p.Cliente.Dni);
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_EMAIL"), p.Cliente.Email ?? "-");
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_TELEFONO"), p.Cliente.Telefono ?? "-");
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_DIRECCION"), p.Cliente.Direccion ?? "-");
                    }
                    y += 8;

                    // ===== PRODUCTO Y COBERTURA =====
                    gfx.DrawString(T("PDF_SEC_PRODUCTO"), FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    if (p.Producto != null)
                    {
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_PRODUCTO"), p.Producto.Nombre);
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_TIPO"), idioma.TraducirCodigo("TIPOSEGURO_", p.Producto.TipoSeguro));
                    }
                    if (p.TipoCobertura != null)
                    {
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_COBERTURA"), p.TipoCobertura.Nombre);
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_CATEGORIA"), idioma.TraducirEnum(p.TipoCobertura.Tipo));
                        DibujarLinea(gfx, x, ref y, T("PDF_LBL_SUMA"), p.TipoCobertura.SumaAsegurada.ToString("C2"));
                        if (p.TipoCobertura.Franquicia.HasValue)
                            DibujarLinea(gfx, x, ref y, T("PDF_LBL_FRANQUICIA"), p.TipoCobertura.Franquicia.Value.ToString("C2"));
                    }
                    y += 12;

                    // ===== VEHICULOS =====
                    gfx.DrawString(p.EsFlota ? T("PDF_SEC_VEHICULOS_FLOTA") : T("PDF_SEC_VEHICULO"),
                                   FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea + 4;

                    var anchosCols = new double[] { 80, 220, 60, 80, ancho - 440 };
                    var headers = new[] { T("PDF_COL_PATENTE"), T("PDF_COL_MARCA_MODELO"), T("PDF_COL_ANIO"), T("PDF_COL_TIPO"), T("PDF_COL_PRIMA") };
                    DibujarFila(gfx, x, anchosCols, ref y, headers, FuenteEtiqueta, XBrushes.White, XBrushes.DarkGray);

                    if (p.Vehiculos != null)
                    {
                        foreach (var pv in p.Vehiculos)
                        {
                            var v = pv.Vehiculo;
                            if (v == null) continue;
                            var bajaTxt = pv.FechaBaja.HasValue ? " " + T("PDF_LBL_BAJA") : "";
                            var celdas = new[]
                            {
                                v.Patente + bajaTxt,
                                v.Marca + " " + v.Modelo,
                                v.AnioFabricacion.ToString(),
                                idioma.TraducirCodigo("TIPOVEHICULO_", v.TipoVehiculo),
                                pv.PrimaVehiculo.ToString("C2")
                            };
                            DibujarFila(gfx, x, anchosCols, ref y, celdas, FuenteTexto, XBrushes.Black, null);
                        }
                    }

                    y += 18;
                    // ===== TOTAL =====
                    gfx.DrawString(T("PDF_SEC_TOTAL"), FuenteSubtitulo, XBrushes.Black, x, y); y += InterLinea;
                    DibujarLinea(gfx, x, ref y, T("PDF_LBL_PRIMA_TOTAL"), p.Prima.ToString("C2"));

                    // ===== FOOTER =====
                    gfx.DrawString(
                        T("PDF_PIE", DateTime.Now.ToString("dd/MM/yyyy HH:mm"), p.NumeroPoliza),
                        FuenteFooter, XBrushes.Gray, x, altoPagina - 25);
                }

                doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        private static string T(string clave, params object[] args) => Textos.T(clave, args);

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
