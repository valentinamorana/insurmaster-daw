using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Arreglos de diseno D-01 a D-07: lo que se puede revisar sin abrir el
    // navegador (marcado, CSS y scripts). La revision visual se hace a mano.
    [TestClass]
    public class DisenoTests
    {
        private static string Raiz()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.sln"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "No se encontro la carpeta de la solucion");
            return dir.FullName;
        }

        private static string Gui(string archivo) => Path.Combine(Raiz(), "CotizadorSeguros.GUI", archivo);

        private static string Css() => File.ReadAllText(Gui(@"Content\Site.css"));

        // Paginas, master y code-behind (sin designer ni carpetas obj/bin).
        private static IEnumerable<string> ArchivosGui(params string[] patrones) =>
            patrones.SelectMany(p => Directory.GetFiles(Path.Combine(Raiz(), "CotizadorSeguros.GUI"), p, SearchOption.TopDirectoryOnly))
                    .Where(f => !f.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase));

        private static string SinComentarios(string texto) =>
            Regex.Replace(Regex.Replace(texto, @"<%--.*?--%>", "", RegexOptions.Singleline), @"<!--.*?-->", "", RegexOptions.Singleline);

        private static string Bloque(string css, string selector)
        {
            var m = Regex.Match(css, @"(^|\n|,)\s*" + Regex.Escape(selector) + @"\s*(,[^{]*)?\{(?<c>[^}]*)\}");
            Assert.IsTrue(m.Success, "No esta el bloque " + selector + " en Site.css");
            return m.Groups["c"].Value;
        }

        private static string Variable(string bloque, string nombre)
        {
            var m = Regex.Match(bloque, Regex.Escape(nombre) + @"\s*:\s*(#[0-9a-fA-F]{3,6})\s*;");
            Assert.IsTrue(m.Success, "Falta " + nombre);
            return m.Groups[1].Value;
        }

        private static Dictionary<string, string> Variables(string css, string selector) =>
            Regex.Matches(Bloque(css, selector), @"(--[\w-]+)\s*:\s*(#[0-9a-fA-F]{3,6})\s*;")
                 .Cast<Match>().GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.Last().Groups[2].Value);

        // ---- D-01: etiquetas de estado ----

        [TestMethod]
        public void D01_CadaVarianteDeEstadoVisualTieneSuReglaEnSiteCss()
        {
            var codigo = File.ReadAllText(Gui("EstadoVisual.cs"));
            var variantes = Regex.Matches(codigo, @"Clase\(""(?<v>[a-z-]+)""\)").Cast<Match>()
                                 .Select(m => m.Groups["v"].Value).Distinct().ToList();
            Assert.IsTrue(variantes.Count >= 15, "Se esperaban las variantes de EstadoVisual");
            var css = Css();
            var faltan = variantes.Where(v => !Regex.IsMatch(css, @"\.estado--" + Regex.Escape(v) + @"\b")).ToList();
            Assert.AreEqual(0, faltan.Count, "Variantes sin regla .estado--x: " + string.Join(", ", faltan));
        }

        [TestMethod]
        public void D01_LasEtiquetasDeEstadoNoSonBotonesNiUsanElBordo()
        {
            var css = Css();
            var estado = Bloque(css, ".estado");
            StringAssert.Contains(estado, "cursor: default");
            StringAssert.Contains(estado, "white-space: nowrap");
            // Ninguna regla .estado--x usa el bordo de la marca (reservado al boton primario).
            var reglas = Regex.Matches(css, @"(?<sel>[^{}]*\.estado--[^{}]*)\{(?<c>[^}]*)\}").Cast<Match>();
            foreach (var r in reglas)
            {
                Assert.IsFalse(Regex.IsMatch(r.Groups["c"].Value, @"--im-acento|#8b1e2d|--bs-primary\b", RegexOptions.IgnoreCase),
                    "Una etiqueta de estado usa el bordo: " + r.Groups["sel"].Value.Trim());
            }
            Assert.IsFalse(Regex.IsMatch(css, @"\.estado[\w-]*:hover"), "Las etiquetas de estado no llevan hover");
        }

        [TestMethod]
        public void D01_NoQuedanBadgesDeBootstrapEnLasPantallas()
        {
            var con = ArchivosGui("*.aspx", "*.Master", "*.cs")
                .Where(f => Regex.IsMatch(SinComentarios(File.ReadAllText(f)), @"\bbadge\b"))
                .Select(Path.GetFileName).ToList();
            Assert.AreEqual(0, con.Count, "Usan badge en vez de .estado/.etiqueta: " + string.Join(", ", con));
        }

        // ---- D-02: columnas de las grillas ----

        [TestMethod]
        public void D02_TodaGrillaEstaDentroDeTableResponsive()
        {
            var faltan = new List<string>();
            foreach (var archivo in ArchivosGui("*.aspx", "*.Master"))
            {
                var lineas = SinComentarios(File.ReadAllText(archivo)).Split('\n');
                for (var i = 0; i < lineas.Length; i++)
                {
                    if (!Regex.IsMatch(lineas[i], @"<asp:GridView\b|<table class=""table")) continue;
                    var antes = string.Join("\n", lineas.Skip(Math.Max(0, i - 4)).Take(Math.Min(4, i)));
                    if (!antes.Contains("table-responsive")) faltan.Add(Path.GetFileName(archivo) + ":" + (i + 1));
                }
            }
            Assert.AreEqual(0, faltan.Count, "Grillas sin .table-responsive: " + string.Join(", ", faltan));
        }

        [TestMethod]
        public void D02_LasClasesDeCeldaUsadasExistenYNoParten()
        {
            var css = Css();
            foreach (var c in new[] { "celda-codigo", "celda-ip", "celda-fecha", "celda-monto", "celda-cantidad" })
                StringAssert.Contains(Bloque(css, "." + c), "white-space: nowrap", c);
            StringAssert.Contains(Bloque(css, ".celda-descripcion"), "white-space: normal");

            var usadas = ArchivosGui("*.aspx")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\bcelda-[a-z]+\b").Cast<Match>().Select(m => m.Value))
                .Distinct().ToList();
            var sinRegla = usadas.Where(u => !Regex.IsMatch(css, @"\." + u + @"\b")).ToList();
            Assert.AreEqual(0, sinRegla.Count, "Clases de celda sin regla: " + string.Join(", ", sinRegla));

            // Las columnas que no se deben partir, en las pantallas del pedido.
            var esperadas = new Dictionary<string, string[]>
            {
                { "Bitacora.aspx", new[] { "celda-ip", "celda-fecha", "celda-descripcion" } },
                { "BackupRestore.aspx", new[] { "celda-fecha", "celda-ruta" } },
                { "Cotizaciones.aspx", new[] { "celda-codigo", "celda-monto", "celda-fecha" } },
                { "Polizas.aspx", new[] { "celda-codigo", "celda-monto", "celda-fecha" } },
                { "SeguridadUsuarios.aspx", new[] { "celda-ip", "celda-fecha" } },
                { "Incidencias.aspx", new[] { "celda-codigo", "celda-fecha", "celda-descripcion" } },
                { "Siniestros.aspx", new[] { "celda-codigo", "celda-monto", "celda-fecha", "celda-descripcion" } },
                { "CuotasVencidas.aspx", new[] { "celda-codigo", "celda-monto", "celda-fecha" } },
                { "HistorialCambios.aspx", new[] { "celda-codigo", "celda-fecha" } },
                { "Reportes.aspx", new[] { "celda-codigo", "celda-monto" } },
            };
            foreach (var e in esperadas)
            {
                var marcado = File.ReadAllText(Gui(e.Key));
                foreach (var clase in e.Value) StringAssert.Contains(marcado, clase, e.Key);
            }
        }

        // ---- D-04: confirmacion de acciones peligrosas ----

        [TestMethod]
        public void D04_RestaurarEsUnBotonPeligrosoChicoConIconoYModal()
        {
            foreach (var pagina in new[] { "BackupRestore.aspx", "Mantenimiento.aspx" })
            {
                var marcado = File.ReadAllText(Gui(pagina));
                var boton = Regex.Match(marcado, @"<asp:LinkButton[^>]*CommandName=""Restaurar"".*?/>", RegexOptions.Singleline).Value;
                StringAssert.Contains(boton, "btn-sm btn-outline-danger", pagina);
                StringAssert.Contains(boton, "icono-restaurar", pagina);
                StringAssert.Contains(boton, "ConfirmarRestaurar(Eval(\"Ruta\"), Eval(\"FechaBackup\"))", pagina);
            }
            // Mantenimiento no usa el master: carga el script por su cuenta.
            StringAssert.Contains(File.ReadAllText(Gui("Mantenimiento.aspx")), "~/Scripts/confirmacion.js");
            StringAssert.Contains(File.ReadAllText(Gui(@"App_Start\BundleConfig.cs")), "~/Scripts/confirmacion.js");
        }

        [TestMethod]
        public void D04_LasAccionesPeligrosasPidenConfirmacionConCasilla()
        {
            var basePagina = File.ReadAllText(Gui("PaginaTraducible.cs"));
            // Restaurar: archivo, fecha, que se pierde y casilla de accion irreversible.
            var restaurar = Regex.Match(basePagina, @"protected string ConfirmarRestaurar\(.*?\n        \}", RegexOptions.Singleline).Value;
            foreach (var parte in new[] { "BACKUP_CONFIRMAR_PERDIDA", "CONFIRMAR_LBL_ARCHIVO", "CONFIRMAR_LBL_FECHA_BACKUP", "Irreversible = true" })
                StringAssert.Contains(restaurar, parte);

            var detalle = File.ReadAllText(Gui("PolizaDetalle.aspx.cs"));
            StringAssert.Contains(detalle, "BtnCancelar.OnClientClick = ConfirmarAccion(");
            StringAssert.Contains(detalle, "BtnDeshacer.OnClientClick = ConfirmarAccion(");
            StringAssert.Contains(detalle, "GrupoValidacion = \"CancelarPoliza\"");

            var seguridad = File.ReadAllText(Gui("SeguridadUsuarios.aspx"));
            StringAssert.Contains(seguridad, "ConfirmarDesbloqueo(Eval(\"NombreUsuario\"))");
            StringAssert.Contains(seguridad, "ConfirmarLevantarIp(Eval(\"Ip\"))");
            // Bloquear ya tiene su modal (pide el motivo): el boton espera la casilla.
            StringAssert.Contains(seguridad, "data-im-requiere=\"chkConfirmarBloqueo\"");
            StringAssert.Contains(File.ReadAllText(Gui("Usuarios.aspx")), "ConfirmarDesbloqueo(Eval(\"NombreUsuario\"))");
        }

        [TestMethod]
        public void D04_ElModalPoneLosTextosComoTextoYNoComoHtml()
        {
            var js = File.ReadAllText(Gui(@"Scripts\confirmacion.js"));
            // innerHTML solo para el esqueleto fijo del modal; los textos van por textContent.
            Assert.AreEqual(1, Regex.Matches(js, @"\.innerHTML\s*=").Count, "innerHTML solo para el esqueleto del modal");
            StringAssert.Contains(js, ".textContent = o.m");
            Assert.IsFalse(js.Contains("eval("), "Sin eval");
        }

        [TestMethod]
        public void D04_NoQuedanConfirmNativosEnAccionesDeLasPantallas()
        {
            // El unico confirm() que queda es el de exportar todos los clientes, que
            // arma un script propio (y el respaldo de ConfirmarAccion sin Bootstrap).
            var permitidos = new[] { "Clientes.aspx.cs", "PaginaTraducible.cs" };
            var con = ArchivosGui("*.aspx", "*.cs")
                .Where(f => File.ReadAllText(f).Contains("return confirm("))
                .Select(Path.GetFileName)
                .Where(n => !permitidos.Contains(n)).ToList();
            Assert.AreEqual(0, con.Count, "Usan confirm() directo: " + string.Join(", ", con));
        }

        // ---- D-05: regla de botones ----

        [TestMethod]
        public void D05_LaReglaDeBotonesEstaDocumentadaAlPrincipioDeSiteCss()
        {
            var inicio = Css().Substring(0, 1500);
            StringAssert.Contains(inicio, "Regla de botones (D-05)");
            foreach (var clase in new[] { ".btn-primary", ".btn-outline-secondary", ".btn-outline-danger" })
                StringAssert.Contains(inicio, clase);
        }

        [TestMethod]
        public void D05_SoloSeUsanLasVariantesDeBotonDeLaRegla()
        {
            var prohibidas = new Regex(@"\bbtn-(warning|info|success|danger|secondary|light|dark)\b");
            var con = new List<string>();
            foreach (var archivo in ArchivosGui("*.aspx", "*.Master", "*.cs"))
            {
                var texto = SinComentarios(File.ReadAllText(archivo));
                foreach (Match m in Regex.Matches(texto, @"(CssClass|class)\s*=\s*""(?<c>[^""]*\bbtn\b[^""]*)"""))
                    if (prohibidas.IsMatch(m.Groups["c"].Value)) con.Add(Path.GetFileName(archivo) + ": " + m.Groups["c"].Value);
            }
            Assert.AreEqual(0, con.Count, "Botones fuera de la regla:\n" + string.Join("\n", con));
        }

        [TestMethod]
        public void D05_LimpiarCancelarYVolverSonSecundarios()
        {
            var mal = new List<string>();
            foreach (var archivo in ArchivosGui("*.aspx"))
            {
                foreach (Match m in Regex.Matches(File.ReadAllText(archivo), @"<asp:(Button|LinkButton|HyperLink)\b[^>]*data-i18n=""BTN_(LIMPIAR|CANCELAR|VOLVER)""[^>]*>", RegexOptions.Singleline))
                {
                    var clase = Regex.Match(m.Value, @"CssClass=""([^""]*)""").Groups[1].Value;
                    if (!clase.Contains("btn-outline-secondary")) mal.Add(Path.GetFileName(archivo) + ": " + clase);
                }
            }
            Assert.AreEqual(0, mal.Count, "Secundarios con otro estilo:\n" + string.Join("\n", mal));
        }

        [TestMethod]
        public void D05_ContrasteDeLosBotones()
        {
            var css = Css();
            var claro = Variables(css, ":root");
            var oscuro = new Dictionary<string, string>(claro);
            foreach (var kv in Variables(css, "[data-bs-theme=\"dark\"]")) oscuro[kv.Key] = kv.Value;

            var informe = new List<string>();
            var fallan = new List<string>();
            void Medir(string nombre, string texto, string fondo)
            {
                var r = AccesibilidadTests.Contraste(texto, fondo);
                var linea = $"{nombre}: {texto} sobre {fondo} = {r:0.00}:1";
                informe.Add(linea);
                if (r < 4.5) fallan.Add(linea);
            }

            // Primario: texto blanco sobre el bordo.
            Medir("primario", "#ffffff", Variable(Bloque(css, ".btn-primary"), "--bs-btn-bg"));
            foreach (var clase in new[] { "btn-outline-primary", "btn-outline-secondary", "btn-outline-danger" })
            {
                var colorClaro = Variable(Bloque(css, "." + clase), "--bs-btn-color");
                var colorOscuro = Variable(Bloque(css, "[data-bs-theme=\"dark\"] ." + clase), "--bs-btn-color");
                Medir(clase + " claro / superficie", colorClaro, claro["--im-superficie"]);
                Medir(clase + " claro / fondo", colorClaro, claro["--im-fondo"]);
                Medir(clase + " oscuro / superficie", colorOscuro, oscuro["--im-superficie"]);
                Medir(clase + " oscuro / fondo", colorOscuro, oscuro["--im-fondo"]);
            }
            // Peligroso con hover: blanco sobre el rojo.
            Medir("btn-outline-danger hover", "#ffffff", Variable(Bloque(css, ".btn-outline-danger"), "--bs-btn-hover-bg"));
            Console.WriteLine(string.Join(Environment.NewLine, informe));
            Assert.AreEqual(0, fallan.Count, "Contraste menor a 4.5:1:\n" + string.Join("\n", fallan));
        }

        // ---- D-06: fechas y montos ----

        [TestMethod]
        public void D06_LasPantallasNoFijanElFormatoDeFechaAMano()
        {
            // Mostrar fechas es cosa de Formato (cultura del idioma). yyyy/MM/dd queda
            // solo como formato de carga (PaginaTraducible.FormatoFecha).
            var con = ArchivosGui("*.aspx", "*.cs")
                .Where(f => Path.GetFileName(f) != "PaginaTraducible.cs" && Path.GetFileName(f) != "Global.asax.cs")
                .Where(f => Regex.IsMatch(File.ReadAllText(f), @"yyyy/MM/dd|\.ToString\(""C\d?""\)"))
                .Select(Path.GetFileName).ToList();
            Assert.AreEqual(0, con.Count, "Formato fijo de fecha o moneda: " + string.Join(", ", con));
            var pdf = File.ReadAllText(Path.Combine(Raiz(), @"CotizadorSeguros.BO\Documentos\GeneradorPdfPoliza.cs"));
            Assert.IsFalse(Regex.IsMatch(pdf, @"yyyy/MM/dd|\.ToString\(""C\d?""\)"), "El PDF usa Formato");
        }

        [TestMethod]
        public void D06_LosCamposDeFechaMuestranElFormatoComoAyudaVisible()
        {
            var basePagina = File.ReadAllText(Gui("PaginaTraducible.cs"));
            StringAssert.Contains(basePagina, "AgregarAyudaFecha();");
            StringAssert.Contains(basePagina, "\"LBL_AYUDA_FECHA\"");
            StringAssert.Contains(basePagina, "aria-describedby");
            // Todos los campos de fecha se marcan igual, asi la ayuda les llega a todos.
            var campos = ArchivosGui("*.aspx")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"<asp:TextBox[^>]*data-fecha=""true""[^>]*>", RegexOptions.Singleline)
                                      .Cast<Match>().Select(m => Path.GetFileName(f) + ": " + m.Value))
                .ToList();
            Assert.IsTrue(campos.Count >= 10, "Se esperaban los campos de fecha de las pantallas");
            var sinPlaceholder = campos.Where(c => !c.Contains("data-i18n-placeholder=\"LBL_FORMATO_FECHA\"")).ToList();
            Assert.AreEqual(0, sinPlaceholder.Count, string.Join("\n", sinPlaceholder));
        }

        // ---- A-26: medidas y estilos en Site.css ----

        [TestMethod]
        public void A26_LasPaginasNoTienenAtributosStyle()
        {
            // Los dos colores de la leyenda del mapa se calculan segun el multiplicador.
            // Mantenimiento no carga Site.css a proposito (ver el comentario de su <head>).
            var permitidos = new[] { "FactoresRiesgo.aspx: background:' + color + ';", "FactoresRiesgo.aspx: border-color:' + color + ';",
                                     "Mantenimiento.aspx: max-width: 840px; margin-top: 4rem;" };
            var con = ArchivosGui("*.aspx", "*.ascx", "*.Master")
                .SelectMany(f => Regex.Matches(SinComentarios(File.ReadAllText(f)), @"\sstyle\s*=\s*""([^""]*)""").Cast<Match>()
                                      .Select(m => Path.GetFileName(f) + ": " + m.Groups[1].Value))
                .Except(permitidos).ToList();
            Assert.AreEqual(0, con.Count, "Estilos escritos en la pagina (van a Site.css):\n" + string.Join("\n", con));

            var css = Css();
            foreach (var clase in new[] { "campo-minutos", "campo-forma-pago", "lista-scroll", "pagina-aviso", "mapa-zonas", "leyenda-nota" })
            {
                Bloque(css, "." + clase);
                Assert.IsTrue(ArchivosGui("*.aspx").Any(f => File.ReadAllText(f).Contains(clase)), clase + " no se usa");
            }
        }

        // ---- A-24: Mensaje en la clase base ----

        [TestMethod]
        public void A24_MensajeEstaSoloEnLaClaseBase_YCadaPaginaQueLoUsaTieneSuPanel()
        {
            var copias = ArchivosGui("*.cs").Where(f => Regex.IsMatch(File.ReadAllText(f), @"\bvoid Mensaje\("))
                                            .Select(Path.GetFileName).ToList();
            CollectionAssert.AreEqual(new[] { "PaginaTraducible.cs" }, copias);

            var usan = ArchivosGui("*.aspx.cs").Where(f => Regex.IsMatch(File.ReadAllText(f), @"(?<![\w.])Mensaje\(")).ToList();
            Assert.IsTrue(usan.Count >= 28, "Se esperaban las paginas que muestran mensajes: " + usan.Count);
            var sinPanel = usan.Where(f => !Regex.IsMatch(SinComentarios(File.ReadAllText(f.Substring(0, f.Length - 3))), @"<asp:Panel\s+ID=""PanelMensaje"""))
                               .Select(Path.GetFileName).ToList();
            Assert.AreEqual(0, sinPanel.Count, "Usan Mensaje sin PanelMensaje: " + string.Join(", ", sinPanel));
        }

        // ---- D-07: tablero ----

        [TestMethod]
        public void D07_ElTableroDelWebmasterTieneLosSieteIndicadores()
        {
            var codigo = File.ReadAllText(Gui("Default.aspx.cs"));
            foreach (var clave in new[]
            {
                "DASHBOARD_KPI_INTEGRIDAD", "DASHBOARD_KPI_BACKUP", "DASHBOARD_KPI_INCIDENCIAS",
                "DASHBOARD_KPI_INCIDENCIAS_OBJETIVO", "DASHBOARD_KPI_SOSPECHOSOS",
                "DASHBOARD_KPI_IPS_BLOQUEADAS", "DASHBOARD_KPI_USUARIOS_BLOQUEADOS"
            })
                StringAssert.Contains(codigo, "\"" + clave + "\"", clave);

            var marcado = File.ReadAllText(Gui("Default.aspx"));
            // Grilla de indicadores del mismo tamano y bloques de abajo en la misma tarjeta.
            StringAssert.Contains(marcado, "row-cols-2 row-cols-md-3 row-cols-xl-4");
            Assert.AreEqual(2, Regex.Matches(marcado, @"card h-100 tablero-bloque").Count);
            var css = Css();
            StringAssert.Contains(Bloque(css, ".kpi-valor--ok"), "--im-estado-verde-texto");
            StringAssert.Contains(Bloque(css, ".kpi-valor--alerta"), "--im-estado-rojo-texto");
        }
    }
}
