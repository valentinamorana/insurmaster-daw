using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Dashboard armado con controles del Toolbox (Panel, Label, HyperLink, Image,
    // ListView, GridView, BulletedList, Chart): la vista Diseño de Visual Studio
    // lo muestra igual que en produccion. El code-behind decide que se ve (segun
    // permisos) y carga los datos; el markup no tiene logica.
    public partial class Default : PaginaTraducible
    {
        // La sesion se controla en Init, antes de cargar el ViewState: si se
        // controlaba recien en Load, un postback de una sesion ya cerrada (ej. Salir
        // despues de un cambio de clave) fallaba la validacion del ViewState y
        // terminaba en la pagina de error.
        protected override void VerificarAcceso()
        {
            if (!SesionSeguridad.HaySesion) DenegarAcceso("Login.aspx");
            // A-01: el tablero muestra datos; con el cambio de contrasena pendiente, no.
            else if (SesionSeguridad.DebeCambiarClave) DenegarAcceso("CambiarClave.aspx");
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                DenegarAcceso("Login.aspx");
                return;
            }

            // Cuando el admin carga el Dashboard se refresca la verificacion de
            // integridad (si la ultima tiene mas de VigenciaVerificacion): detecta
            // tampering en vivo sin reiniciar la app.
            if (UsuarioTienePatente(CodigoPatente.VerBitacora) || UsuarioTienePatente(CodigoPatente.Webmaster))
            {
                VerificadorIntegridad.VerificarEnSegundoPlanoSiVencida();
            }

            CargarEncabezado();
            CargarAvisoBackup();
            CargarIntegridad();
            CargarIndicadores();
            CargarModulos();
            CargarGraficos();
            CargarActividad();   // antes que los accesos: define el ancho de esa columna
            CargarAccesos();
        }

        // ---- Encabezado ----

        private void CargarEncabezado()
        {
            LblUsuario.Text = HttpUtility.HtmlEncode(Convert.ToString(Session["NombreUsuario"]));
            LblFecha.Text = HttpUtility.HtmlEncode(Formato.Fecha(DateTime.Now));
        }

        // ---- Aviso del backup automatico del login: se muestra una sola vez ----

        private const string ClaveAvisoBackup = "AvisoBackup";
        private const string ClaveAvisoBackupCss = "AvisoBackupCss";

        public static void AvisarBackup(string texto, string css)
        {
            var sesion = HttpContext.Current?.Session;
            if (sesion == null) return;
            sesion[ClaveAvisoBackup] = texto;
            sesion[ClaveAvisoBackupCss] = css;
        }

        private string _avisoBackup;
        private string _avisoBackupCss;

        protected override void OnLoad(EventArgs e)
        {
            _avisoBackup = Session[ClaveAvisoBackup] as string;
            _avisoBackupCss = Session[ClaveAvisoBackupCss] as string ?? "alert-info";
            Session.Remove(ClaveAvisoBackup);
            Session.Remove(ClaveAvisoBackupCss);
            base.OnLoad(e);
        }

        private void CargarAvisoBackup()
        {
            PnlAvisoBackup.Visible = !string.IsNullOrEmpty(_avisoBackup);
            if (!PnlAvisoBackup.Visible) return;
            PnlAvisoBackup.CssClass = "alert " + _avisoBackupCss + " alert-dismissible fade show";
            LblAvisoBackup.Text = HttpUtility.HtmlEncode(_avisoBackup);
        }

        // ---- Integridad comprometida (VER_BITACORA / WEBMASTER) ----

        private void CargarIntegridad()
        {
            var diferencias = VerificadorIntegridad.UltimasDiferencias;
            PnlIntegridad.Visible = (UsuarioTienePatente(CodigoPatente.VerBitacora) || UsuarioTienePatente(CodigoPatente.Webmaster))
                                    && diferencias.Count > 0;
            BtnRestablecer.Visible = PnlIntegridad.Visible && UsuarioTienePatente(CodigoPatente.Webmaster);
            BtnRestablecer.OnClientClick = Confirmar("DASHBOARD_CONFIRMAR_ACEPTAR");
            if (!PnlIntegridad.Visible) return;

            GrdIntegridad.DataSource = diferencias;
            GrdIntegridad.DataBind();
            BltDetalleIntegridad.DataSource = diferencias;
            BltDetalleIntegridad.DataBind();
        }

        protected void BtnRestablecer_Click(object sender, EventArgs e)
        {
            if (!UsuarioTienePatente(CodigoPatente.Webmaster)) return;  // doble check defensivo
            // La BO puede rechazarlo (p. ej. diferencias en usuarios o permisos): solo
            // se registra el reseteo si realmente se hizo.
            if (VerificadorIntegridad.RecalcularTodo() == ResultadoRecalculo.Realizado)
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, "Integridad",
                    "Webmaster reseteo baseline de DVH/DVV. Los datos actuales quedan como referencia.",
                    SeveridadBitacora.Warning);
            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // ---- Indicadores (cada uno solo para quien tiene acceso a ese modulo) ----

        protected sealed class Indicador
        {
            public string Icono { get; set; }
            public string Valor { get; set; }
            public string Titulo { get; set; }
            public string Url { get; set; }
            public string ClaseValor { get; set; } = "kpi-valor";
            public string ClaseTarjeta { get; set; } = ClaseTarjetaBase;
        }

        private const string ClaseTarjetaBase = "card kpi h-100 text-center text-decoration-none";

        private void CargarIndicadores()
        {
            var indicadores = new List<Indicador>();

            // Un indicador que falla (base lenta, permisos) no tumba el dashboard.
            void Agregar(string icono, string clave, string url, Func<string> valor, string variante = null)
            {
                try
                {
                    var indicador = new Indicador { Icono = icono, Titulo = T(clave), Url = url, Valor = valor() };
                    if (variante != null)
                    {
                        indicador.ClaseValor += " kpi-valor--" + variante;
                        indicador.ClaseTarjeta += " kpi--" + variante;
                    }
                    indicadores.Add(indicador);
                }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Dashboard] " + clave + ": " + ex.Message); }
            }

            // D-07: integridad primero y con color (verde sana, rojo comprometida). Usa la
            // ultima verificacion, la misma que arma el aviso de arriba.
            if (UsuarioTienePatente(CodigoPatente.VerBitacora) || UsuarioTienePatente(CodigoPatente.Webmaster))
            {
                var sana = VerificadorIntegridad.UltimasDiferencias.Count == 0;
                Agregar("escudo", "DASHBOARD_KPI_INTEGRIDAD", "~/Bitacora.aspx?modulo=Integridad",
                    () => T(sana ? "DASHBOARD_KPI_INTEGRIDAD_SANA" : "DASHBOARD_KPI_INTEGRIDAD_COMPROMETIDA"),
                    sana ? "ok" : "alerta");
            }

            if (UsuarioTienePatente(CodigoPatente.AbmCliente))
                Agregar("clientes", "DASHBOARD_KPI_CLIENTES", "~/Clientes.aspx",
                    () => new BO_Cliente().Listar().Count.ToString("N0"));

            // Cotizaciones vigentes con el mismo criterio que la grilla de Cotizaciones
            // (BO_Cotizacion.EstadoEfectivo: una Activa con la vigencia pasada es Vencida).
            if (UsuarioTienePatente(CodigoPatente.Cotizar))
                Agregar("cotizaciones", "DASHBOARD_KPI_COTIZACIONES", "~/Cotizaciones.aspx",
                    () => new BO_Cotizacion().ListarSinRelaciones()
                        .Count(c => c.Activo && BO_Cotizacion.EstadoEfectivo(c) == EstadoCotizacion.Activa)
                        .ToString("N0"));

            if (UsuarioTienePatente(CodigoPatente.EmitirPoliza) || UsuarioTienePatente(CodigoPatente.EndosarPoliza))
            {
                // Vigentes con el criterio del dominio: Poliza.EstaVigente (activa y
                // Vigente o Renovada) y que no haya vencido por fecha (BO_Poliza.EstaVencida,
                // el mismo calculo que usa EstadoEfectivo). Antes se excluian las renovadas.
                List<Poliza> vigentes = null;
                List<Poliza> Vigentes() => vigentes ?? (vigentes = new BO_Poliza().ListarSinRelaciones()
                    .Where(p => p.EstaVigente && !BO_Poliza.EstaVencida(p)).ToList());
                Agregar("polizas", "DASHBOARD_KPI_POLIZAS", "~/Polizas.aspx", () => Vigentes().Count.ToString("N0"));
                Agregar("prima", "DASHBOARD_KPI_PRIMA", "~/Polizas.aspx", () => Formato.Moneda(Vigentes().Sum(p => p.Prima), 0));
            }

            if (UsuarioTienePatente(CodigoPatente.Webmaster))
                Agregar("backup", "DASHBOARD_KPI_BACKUP", "~/BackupRestore.aspx", () =>
                {
                    var ultimo = new BO_Backup().UltimoBackup();
                    return ultimo.HasValue ? BO_Backup.HaceCuanto(ultimo.Value) : "-";
                });

            // RF-06: incidencias pendientes y resueltas dentro del objetivo de 4 horas
            // (ultimos 30 dias).
            if (UsuarioTienePatente(BO_Incidencia.PatenteGestionar))
            {
                IndicadoresIncidencias inc = null;
                IndicadoresIncidencias Inc() => inc ?? (inc = new BO_Incidencia().Indicadores());
                Agregar("bitacora", "DASHBOARD_KPI_INCIDENCIAS", "~/Incidencias.aspx", () => Inc().Abiertas.ToString("N0"));
                Agregar("reloj-gris", "DASHBOARD_KPI_INCIDENCIAS_OBJETIVO", "~/Incidencias.aspx", () =>
                    Inc().PorcentajeEnObjetivo.HasValue
                        ? T("DASHBOARD_KPI_OBJETIVO_VALOR", Inc().ResueltasEnObjetivo, Inc().Resueltas, Inc().PorcentajeEnObjetivo.Value.ToString("N0"))
                        : "-");
            }

            // RF-03: actividad sospechosa de hoy e IP bloqueadas ahora (webmaster).
            if (UsuarioTienePatente(BO_Usuario.PatenteBloquearUsuario))
            {
                int sospechosos = -1, ips = -1;
                void Leer() { if (sospechosos < 0) DetectorActividadSospechosa.Indicadores(out sospechosos, out ips); }
                Agregar("ojo", "DASHBOARD_KPI_SOSPECHOSOS", "~/Bitacora.aspx", () => { Leer(); return sospechosos.ToString("N0"); });
                Agregar("candado", "DASHBOARD_KPI_IPS_BLOQUEADAS", "~/SeguridadUsuarios.aspx", () => { Leer(); return ips.ToString("N0"); });
                Agregar("usuario", "DASHBOARD_KPI_USUARIOS_BLOQUEADOS", "~/SeguridadUsuarios.aspx",
                    () => new BO_Usuario().ListarParaSeguridad().Count(u => u.Bloqueado).ToString("N0"));
            }

            LvIndicadores.Visible = indicadores.Count > 0;
            LvIndicadores.DataSource = indicadores;
            LvIndicadores.DataBind();
        }

        // ---- Tarjetas de modulos ----

        private void CargarModulos()
        {
            PnlModClientes.Visible = UsuarioTienePatente(CodigoPatente.AbmCliente);
            PnlModCotizaciones.Visible = UsuarioTienePatente(CodigoPatente.Cotizar);
            PnlModPolizas.Visible = UsuarioTienePatente(CodigoPatente.EmitirPoliza) || UsuarioTienePatente(CodigoPatente.EndosarPoliza);
        }

        // ---- Graficos (asp:Chart) ----
        // Series, ejes y colores estan declarados en el markup (se ven en Diseño);
        // aca se cargan los puntos, los textos traducidos y la escala del eje.
        // Colores validados (banda de luminosidad, daltonismo, contraste): el bordo
        // de la marca (#8b1e2d) es demasiado oscuro para una serie, se usa #b0303f.

        private const int MesesGrafico = 6;

        protected sealed class FilaMes
        {
            public string Mes { get; set; }
            public int Cotizaciones { get; set; }
            public int Polizas { get; set; }
        }

        protected sealed class FilaZona
        {
            public string Zona { get; set; }
            public int Clientes { get; set; }
        }

        // Cultura del idioma activo para los nombres de los meses (cualquier idioma creado
        // en el ABM con un codigo valido: "en", "pt", "fr"...); si no se reconoce, es-AR.
        private System.Globalization.CultureInfo CulturaDelIdioma()
        {
            if (CodigoIdioma == "es") return System.Globalization.CultureInfo.GetCultureInfo("es-AR");
            try { return System.Globalization.CultureInfo.GetCultureInfo(CodigoIdioma); }
            catch (System.Globalization.CultureNotFoundException) { return System.Globalization.CultureInfo.GetCultureInfo("es-AR"); }
        }

        private void CargarGraficos()
        {
            var muestraCotizaciones = UsuarioTienePatente(CodigoPatente.Cotizar);
            var muestraPolizas = UsuarioTienePatente(CodigoPatente.EmitirPoliza) || UsuarioTienePatente(CodigoPatente.EndosarPoliza);
            var porMes = new List<FilaMes>();
            var porZona = new List<FilaZona>();
            try
            {
                if (muestraCotizaciones || muestraPolizas)
                {
                    var desde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(MesesGrafico - 1));
                    var cot = muestraCotizaciones
                        ? new BO_Cotizacion().ListarSinRelaciones().Where(c => c.Fecha >= desde).Select(c => c.Fecha).ToList()
                        : new List<DateTime>();
                    var pol = muestraPolizas
                        ? new BO_Poliza().ListarSinRelaciones().Where(p => p.FechaCreacion >= desde).Select(p => p.FechaCreacion).ToList()
                        : new List<DateTime>();
                    var cultura = CulturaDelIdioma();
                    for (var i = 0; i < MesesGrafico; i++)
                    {
                        var mes = desde.AddMonths(i);
                        porMes.Add(new FilaMes
                        {
                            Mes = cultura.DateTimeFormat.GetAbbreviatedMonthName(mes.Month).TrimEnd('.') + " " + mes.ToString("yy"),
                            Cotizaciones = cot.Count(f => f.Year == mes.Year && f.Month == mes.Month),
                            Polizas = pol.Count(f => f.Year == mes.Year && f.Month == mes.Month)
                        });
                    }
                }

                if (UsuarioTienePatente(CodigoPatente.AbmCliente))
                {
                    foreach (var kv in new BO_Cliente().ConteoPorZona().OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key))
                        porZona.Add(new FilaZona { Zona = kv.Key == "(sin asignar)" ? T("DASHBOARD_LBL_SIN_ZONA") : kv.Key, Clientes = kv.Value });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Dashboard] graficos: " + ex.Message);
                porMes.Clear();
                porZona.Clear();
            }

            var hayMes = porMes.Count > 0;
            var hayZona = porZona.Count > 0;
            PnlGraficos.Visible = hayMes || hayZona;
            PnlGraficoMes.Visible = hayMes;
            PnlGraficoZona.Visible = hayZona;
            PnlGraficoMes.CssClass = hayZona ? "col-lg-7" : "col-lg-8";
            PnlGraficoZona.CssClass = hayMes ? "col-lg-5" : "col-lg-8";

            if (hayMes) CargarGraficoPorMes(porMes, muestraCotizaciones, muestraPolizas);
            if (hayZona) CargarGraficoPorZona(porZona);
        }

        private void CargarGraficoPorMes(List<FilaMes> porMes, bool muestraCotizaciones, bool muestraPolizas)
        {
            var claveTitulo = muestraCotizaciones && muestraPolizas ? "DASHBOARD_GRAF_MES"
                : muestraCotizaciones ? "DASHBOARD_GRAF_MES_COT" : "DASHBOARD_GRAF_MES_POL";
            Etiquetar(LblTituloGraficoMes, claveTitulo);
            Etiquetar(LblSubtituloGraficoMes, "DASHBOARD_GRAF_MES_SUB", MesesGrafico);

            var serieCot = ChartPorMes.Series["Cotizaciones"];
            var seriePol = ChartPorMes.Series["Polizas"];
            serieCot.LegendText = T("MENU_COTIZACIONES");
            seriePol.LegendText = T("DASHBOARD_LBL_POLIZAS_EMITIDAS");
            foreach (var f in porMes)
            {
                serieCot.Points.AddXY(f.Mes, f.Cotizaciones);
                seriePol.Points.AddXY(f.Mes, f.Polizas);
            }
            // Solo las series que el usuario puede ver; la leyenda solo con dos series.
            if (!muestraCotizaciones) ChartPorMes.Series.Remove(serieCot);
            if (!muestraPolizas) ChartPorMes.Series.Remove(seriePol);
            ChartPorMes.Legends["Leyenda"].Enabled = muestraCotizaciones && muestraPolizas;

            // Eje Y con marcas enteras "redondas" (0, 2, 4...; 0, 5, 10...).
            var valorMaximo = porMes.Max(f => Math.Max(muestraCotizaciones ? f.Cotizaciones : 0, muestraPolizas ? f.Polizas : 0));
            var (maximo, paso) = Escala(valorMaximo);
            var ejeY = ChartPorMes.ChartAreas["Principal"].AxisY;
            ejeY.Minimum = 0;
            ejeY.Maximum = maximo;
            ejeY.Interval = paso;

            ChartPorMes.AlternateText = T(claveTitulo) + ". " + T("DASHBOARD_GRAF_MES_SUB", MesesGrafico) + ".";

            GrdPorMes.Columns[1].Visible = muestraCotizaciones;
            GrdPorMes.Columns[2].Visible = muestraPolizas;
            GrdPorMes.DataSource = porMes;
            GrdPorMes.DataBind();
        }

        private void CargarGraficoPorZona(List<FilaZona> porZona)
        {
            var serie = ChartPorZona.Series["Clientes"];
            foreach (var z in porZona) serie.Points.AddXY(z.Zona, z.Clientes);

            // Alto segun la cantidad de zonas; margen a la derecha para el valor en la punta.
            ChartPorZona.Height = Unit.Pixel(Math.Max(120, 24 + porZona.Count * 34));
            var ejeY = ChartPorZona.ChartAreas["Principal"].AxisY;
            ejeY.Minimum = 0;
            ejeY.Maximum = Math.Ceiling(Math.Max(1, porZona.Max(z => z.Clientes)) * 1.15);

            ChartPorZona.AlternateText = T("DASHBOARD_GRAF_ZONA") + ". " + T("DASHBOARD_GRAF_ZONA_SUB") + ".";

            GrdPorZona.DataSource = porZona;
            GrdPorZona.DataBind();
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

        // ---- Actividad reciente (bitacora) ----

        private int _cantidadActividad;

        private void CargarActividad()
        {
            var actividad = new List<EventoBitacora>();
            if (UsuarioTienePatente(CodigoPatente.VerBitacora))
            {
                try { actividad = BO_Bitacora.Listar(new FiltroBitacora { TamanioPagina = 6 }).Eventos; }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[Dashboard] actividad: " + ex.Message); }
            }
            _cantidadActividad = actividad.Count;
            PnlActividad.Visible = actividad.Count > 0;
            LvActividad.DataSource = actividad;
            LvActividad.DataBind();
        }

        // " · usuario" (vacio si el evento no tiene usuario). Lo encodea el Literal.
        protected string ConUsuario(object nombreUsuario)
        {
            var nombre = nombreUsuario as string;
            return string.IsNullOrEmpty(nombre) ? "" : " · " + nombre;
        }

        // ---- Accesos rapidos (catalogos y administracion, segun permisos) ----

        protected sealed class Acceso
        {
            public string Icono { get; set; }
            public string Titulo { get; set; }
            public string Url { get; set; }
        }

        // Con actividad al lado la columna es angosta (3 por fila); sola, 4 por fila.
        protected string ClaseColumnaAcceso => _cantidadActividad > 0 ? "col-6 col-sm-4" : "col-6 col-sm-4 col-lg-3";

        private void CargarAccesos()
        {
            var lista = new List<Acceso>();
            void Si(string patente, string icono, string clave, string url)
            {
                if (UsuarioTienePatente(patente)) lista.Add(new Acceso { Icono = icono, Titulo = T(clave), Url = url });
            }
            Si(CodigoPatente.AbmProducto, "productos", "MENU_PRODUCTOS", "~/Productos.aspx");
            Si(CodigoPatente.AbmCobertura, "coberturas", "MENU_COBERTURAS", "~/Coberturas.aspx");
            Si(CodigoPatente.AbmFactor, "factores", "MENU_FACTORES", "~/FactoresRiesgo.aspx");
            Si(CodigoPatente.AbmDescuento, "descuentos", "MENU_DESCUENTOS", "~/Descuentos.aspx");
            Si(CodigoPatente.AbmUsuario, "usuarios", "MENU_USUARIOS", "~/Usuarios.aspx");
            Si(CodigoPatente.AbmIdioma, "idiomas", "MENU_IDIOMAS", "~/Idiomas.aspx");
            Si(CodigoPatente.VerBitacora, "bitacora", "MENU_BITACORA", "~/Bitacora.aspx");
            Si(CodigoPatente.Webmaster, "backup", "MENU_BACKUP", "~/BackupRestore.aspx");
            Si(BO_HistorialCambios.Patente, "bitacora", "CAMBIOS_TIT", "~/HistorialCambios.aspx");
            if (UsuarioTienePatente(BO_Reportes.PatenteVerReportes) || UsuarioTienePatente(BO_Incidencia.PatenteGestionar))
                lista.Add(new Acceso { Icono = "reportes", Titulo = T("MENU_REPORTES"), Url = "~/Reportes.aspx" });
            if (UsuarioTienePatente(BO_Siniestro.PatenteDenunciar) || UsuarioTienePatente(BO_Siniestro.PatenteResolver))
                lista.Add(new Acceso { Icono = "siniestros", Titulo = T("MENU_SINIESTROS"), Url = "~/Siniestros.aspx" });
            Si(BO_Cuota.PatenteRegistrarPago, "cuotas", "MENU_CUOTAS", "~/CuotasVencidas.aspx");
            Si(BO_Incidencia.PatenteGestionar, "escudo", "MENU_INCIDENCIAS", "~/Incidencias.aspx");

            PnlAccesos.Visible = lista.Count > 0;
            PnlAccesos.CssClass = _cantidadActividad > 0 ? "col-lg-6" : "col-lg-10";
            LvAccesos.DataSource = lista;
            LvAccesos.DataBind();
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);
    }
}
