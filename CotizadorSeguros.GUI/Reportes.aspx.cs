using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Reportes de gestion (RF-08). Conversion, primas, polizas por vencer y mora con
    // VER_REPORTES; seguridad con GESTIONAR_INCIDENCIAS. La BO vuelve a controlar
    // la patente en cada consulta y exportacion.
    public partial class Reportes : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Reportes.PatenteVerReportes, BO_Incidencia.PatenteGestionar };

        private readonly BO_Reportes _bo = new BO_Reportes();

        // Un bloque de tablas chicas (primas por producto, intentos por resultado...).
        protected sealed class BloqueReporte
        {
            public string Titulo { get; set; }
            public string Columna { get; set; }
            public List<GrupoReporte> Grupos { get; set; }
            public int Cantidad => Grupos.Count;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            PhGestion.Visible = SesionSeguridad.TienePatente(BO_Reportes.PatenteVerReportes);
            PhSeguridad.Visible = SesionSeguridad.TienePatente(BO_Incidencia.PatenteGestionar);
            if (IsPostBack) return;
            DdlDias.Items.Clear();
            foreach (var d in BO_Reportes.DiasPorVencer)
                DdlDias.Items.Add(new ListItem(T("REPORTES_LBL_DIAS_N", d), d.ToString()));
            PeriodoPorDefecto();
            Cargar();
        }

        private void PeriodoPorDefecto()
        {
            var hoy = DateTime.Today;
            TxtDesde.Text = Formato.TextoFecha(new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-5));
            TxtHasta.Text = Formato.TextoFecha(hoy);
        }

        private bool LeerPeriodo(out DateTime desde, out DateTime hasta)
        {
            hasta = DateTime.MinValue;
            if (!TryFecha(TxtDesde.Text, out desde) || !TryFecha(TxtHasta.Text, out hasta))
            {
                Mensaje(T("ERR_REPORTES_FECHA"), "alert-warning");
                return false;
            }
            try { BO_Reportes.ValidarRango(desde, hasta); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-warning"); return false; }
            return true;
        }

        private int Dias => int.TryParse(DdlDias.SelectedValue, out var d) ? d : BO_Reportes.DiasPorVencer[0];

        private void Cargar()
        {
            if (!LeerPeriodo(out var desde, out var hasta)) return;
            try
            {
                if (PhGestion.Visible)
                {
                    var conv = _bo.Conversion(desde, hasta);
                    LitCotizadas.Text = Formato.Numero(conv.Total.Cotizadas);
                    LitConvertidas.Text = Formato.Numero(conv.Total.Convertidas);
                    LitVencidas.Text = Formato.Numero(conv.Total.Vencidas);
                    LitConversion.Text = HttpUtility.HtmlEncode(Porcentaje(conv.Total.PorcentajeConversion));
                    GridConversion.DataSource = conv.PorMes;
                    GridConversion.DataBind();

                    var primas = _bo.Primas(desde, hasta);
                    LitPrimasTotal.Text = T("REPORTES_LBL_PRIMAS_TOTAL", Formato.Numero(primas.Polizas), Formato.Moneda(primas.Total));
                    RptPrimas.DataSource = new[]
                    {
                        new BloqueReporte { Titulo = T("REPORTES_TIT_PRIMAS_PRODUCTO"), Columna = T("REPORTES_COL_PRODUCTO"), Grupos = primas.PorProducto },
                        new BloqueReporte { Titulo = T("REPORTES_TIT_PRIMAS_COBERTURA"), Columna = T("REPORTES_COL_COBERTURA"), Grupos = primas.PorCobertura },
                        new BloqueReporte { Titulo = T("REPORTES_TIT_PRIMAS_ZONA"), Columna = T("REPORTES_COL_ZONA"), Grupos = primas.PorZona },
                        new BloqueReporte { Titulo = T("REPORTES_TIT_PRIMAS_MES"), Columna = T("REPORTES_COL_MES"),
                            Grupos = primas.PorMes.Select(g => new GrupoReporte { Grupo = BO_Reportes.NombreMes(g.Grupo), Cantidad = g.Cantidad, Monto = g.Monto }).ToList() }
                    };
                    RptPrimas.DataBind();
                    CargarPorVencer();
                    GridMora.DataSource = _bo.Mora();
                    GridMora.DataBind();
                }
                if (PhSeguridad.Visible)
                {
                    var seg = _bo.Seguridad(desde, hasta);
                    var idioma = SujetoIdioma.Actual;
                    RptSeguridad.DataSource = new[]
                    {
                        new BloqueReporte { Titulo = T("REPORTES_TIT_INTENTOS"),
                            Grupos = seg.IntentosPorResultado.Select(g => new GrupoReporte { Grupo = idioma.TraducirCodigo("MOTIVOINTENTOLOGIN_", g.Grupo), Cantidad = g.Cantidad }).ToList() },
                        new BloqueReporte { Titulo = T("REPORTES_TIT_BLOQUEOS"), Grupos = new List<GrupoReporte>
                        {
                            new GrupoReporte { Grupo = T("REPORTES_LBL_BLOQUEOS_USUARIO"), Cantidad = seg.BloqueosUsuarioAutomaticos },
                            new GrupoReporte { Grupo = T("REPORTES_LBL_USUARIOS_BLOQUEADOS"), Cantidad = seg.UsuariosBloqueadosAhora },
                            new GrupoReporte { Grupo = T("REPORTES_LBL_USUARIOS_BLOQUEADOS_MANUAL"), Cantidad = seg.UsuariosBloqueadosManualAhora },
                            new GrupoReporte { Grupo = T("REPORTES_LBL_BLOQUEOS_IP"), Cantidad = seg.BloqueosIp },
                            new GrupoReporte { Grupo = T("REPORTES_LBL_IPS_BLOQUEADAS"), Cantidad = seg.IpsBloqueadasAhora }
                        } },
                        new BloqueReporte { Titulo = T("REPORTES_TIT_INCIDENCIAS"),
                            Grupos = seg.IncidenciasPorEstado.Select(g => new GrupoReporte { Grupo = idioma.TraducirCodigo("ESTADOINCIDENCIA_", g.Grupo), Cantidad = g.Cantidad }).ToList() }
                    };
                    RptSeguridad.DataBind();
                }
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        private void CargarPorVencer()
        {
            GridPorVencer.DataSource = _bo.PorVencer(Dias);
            GridPorVencer.DataBind();
        }

        protected void BtnFiltrar_Click(object sender, EventArgs e) => Cargar();

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            PeriodoPorDefecto();
            Cargar();
        }

        protected void DdlDias_SelectedIndexChanged(object sender, EventArgs e)
        {
            try { CargarPorVencer(); }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void Exportar_Command(object sender, CommandEventArgs e)
        {
            if (!Enum.TryParse(e.CommandArgument as string, out TipoReporte tipo)) return;
            if (!LeerPeriodo(out var desde, out var hasta)) return;
            var csv = e.CommandName == "Csv";
            byte[] bytes;
            try
            {
                bytes = csv ? _bo.ExportarCsv(tipo, desde, hasta, Dias) : _bo.ExportarPdf(tipo, desde, hasta, Dias);
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); return; }

            Response.Clear();
            Response.ContentType = csv ? "text/csv" : "application/pdf";
            Response.AddHeader("Content-Disposition",
                $"attachment;filename=reporte_{tipo.ToString().ToLowerInvariant()}_{DateTime.Now:yyyyMMdd_HHmm}.{(csv ? "csv" : "pdf")}");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        protected static string EstadoCss(object v) => EstadoVisual.Css(v);

        protected static string Mes(object anio, object mes) => BO_Reportes.NombreMes(Convert.ToInt32(anio), Convert.ToInt32(mes));

        protected static string Porcentaje(object pct) =>
            pct is double p ? Formato.Numero((decimal)p, 1) + " %" : "-";

        protected static string ValorBarra(object pct) =>
            pct is double p ? Math.Round(Math.Max(0, Math.Min(100, p))).ToString(System.Globalization.CultureInfo.InvariantCulture) : "0";

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
