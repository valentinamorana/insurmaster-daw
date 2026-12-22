using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-10: auditoria de textos. Recorre el codigo fuente (no la base):
    //  1. toda clave usada (data-i18n*, AccessibleHeaderText, ClaveTitulo, T("..."),
    //     Textos.T("..."), Etiquetar, Confirmar) existe en TraduccionesSemilla;
    //  2. toda clave tiene texto en es y en en (borrar el ingles de una la hace fallar);
    //  3. ningun .aspx / .Master tiene texto visible fuera de una clave;
    //  4. el C# de la GUI no asigna textos fijos a controles, y la BO no arma
    //     mensajes de error sin clave.
    // Lo que se muestra tal cual a proposito (la marca, simbolos) esta en Excepciones.
    [TestClass]
    public class TraduccionesTests
    {
        // Textos que se muestran igual en todos los idiomas.
        private static readonly HashSet<string> Excepciones = new HashSet<string>(StringComparer.Ordinal)
        {
            "Insur", "Master", "InsurMaster",   // la marca (login, navbar, PDF)
            "Español", "English",               // nombre de cada idioma en su idioma (selector)
            // Ejemplos de lo que se escribe en el campo (placeholder): son datos, no texto.
            "en", "CLIENTES_BTN_NUEVO", "CLIENTES",       // Idiomas.aspx: codigo, clave y modulo
            "jperez", "jperez@insurmaster.com",           // Usuarios.aspx: usuario y correo
        };

        private static string Raiz()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.sln"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "No se encontro la carpeta de la solucion");
            return dir.FullName;
        }

        private static IEnumerable<string> Archivos(string carpeta, params string[] patrones)
        {
            var raiz = Path.Combine(Raiz(), carpeta);
            return patrones.SelectMany(p => Directory.GetFiles(raiz, p, SearchOption.AllDirectories))
                           .Where(f => !f.Contains(@"\bin\") && !f.Contains(@"\obj\") && !f.Contains(@"\packages\")
                                       && !f.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase));
        }

        private static string Relativo(string f) => f.Substring(Raiz().Length + 1);

        private static readonly Dictionary<string, TraduccionesSemilla.Entrada> PorClave =
            TraduccionesSemilla.Entradas.GroupBy(e => e.Clave).ToDictionary(g => g.Key, g => g.First());

        // ---- 1. Claves usadas ----

        private const string Clave = @"([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)";

        private static readonly Regex[] UsosMarcado =
        {
            new Regex(@"data-i18n(?:-aria|-placeholder)?\s*=\s*""" + Clave + @""""),
            new Regex(@"AccessibleHeaderText\s*=\s*""" + Clave + @""""),
            new Regex(@"ClaveTitulo\s*=\s*""" + Clave + @""""),
            new Regex(@"(?<![A-Za-z_.])T\(\s*""" + Clave + @"""\s*[,)]"),
        };

        private static readonly Regex[] UsosCodigo =
        {
            new Regex(@"(?<![A-Za-z_])(?:Textos\.)?T\(\s*""" + Clave + @"""\s*[,)]"),
            new Regex(@"\bTraducir\(\s*""" + Clave + @"""\s*[,)]"),
            new Regex(@"\bEtiquetar\([^;]*?,\s*""" + Clave + @"""\s*[,)]"),
            new Regex(@"\bConfirmar\(\s*""" + Clave + @"""\s*\)"),
            new Regex(@"\[""data-i18n(?:-aria|-placeholder)?""\]\s*=\s*""" + Clave + @""""),
        };

        private static IEnumerable<(string archivo, string clave)> ClavesUsadas()
        {
            foreach (var f in Archivos("CotizadorSeguros.GUI", "*.aspx", "*.Master", "*.ascx"))
            {
                var texto = File.ReadAllText(f);
                foreach (var rx in UsosMarcado)
                    foreach (Match m in rx.Matches(texto)) yield return (Relativo(f), m.Groups[1].Value);
            }
            foreach (var f in Archivos("CotizadorSeguros.GUI", "*.cs").Concat(Archivos("CotizadorSeguros.BO", "*.cs")))
            {
                if (f.EndsWith("TraduccionesSemilla.cs")) continue;
                var texto = File.ReadAllText(f);
                foreach (var rx in UsosCodigo)
                    foreach (Match m in rx.Matches(texto)) yield return (Relativo(f), m.Groups[1].Value);
            }
        }

        [TestMethod]
        public void RF10_TodaClaveUsadaExiste()
        {
            var faltan = ClavesUsadas().Where(u => !PorClave.ContainsKey(u.clave))
                                       .Select(u => u.archivo + ": " + u.clave).Distinct().OrderBy(x => x).ToList();
            Assert.AreEqual(0, faltan.Count, "Claves usadas que no existen:\n" + string.Join("\n", faltan));
        }

        [TestMethod]
        public void RF10_LaAuditoriaEncuentraClaves()
        {
            // Que las expresiones sigan encontrando usos (si no, la prueba de arriba pasaria vacia).
            var usadas = ClavesUsadas().Select(u => u.clave).Distinct().Count();
            Assert.IsTrue(usadas > 500, "Solo se encontraron " + usadas + " claves usadas");
        }

        // ---- 2. es y en ----

        [TestMethod]
        public void RF10_TodaClaveTieneEspanolEIngles()
        {
            var faltan = TraduccionesSemilla.Entradas
                .Where(e => string.IsNullOrWhiteSpace(e.Texto(TraduccionesSemilla.CodigoEspanol))
                         || string.IsNullOrWhiteSpace(e.Texto(TraduccionesSemilla.CodigoIngles)))
                .Select(e => e.Clave).ToList();
            Assert.AreEqual(0, faltan.Count, "Claves sin texto en es o en en:\n" + string.Join("\n", faltan));
        }

        [TestMethod]
        public void RF10_NoHayClavesRepetidas()
        {
            var repetidas = TraduccionesSemilla.Entradas.GroupBy(e => e.Clave).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.AreEqual(0, repetidas.Count, "Claves repetidas:\n" + string.Join("\n", repetidas));
        }

        // Los argumentos {0}, {1}... son los mismos en los dos idiomas.
        [TestMethod]
        public void RF10_LosArgumentosCoincidenEnLosDosIdiomas()
        {
            var rx = new Regex(@"\{(\d+)(?:[,:][^}]*)?\}");
            IEnumerable<string> Args(string s) => rx.Matches(s ?? "").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x);
            var distintas = TraduccionesSemilla.Entradas
                .Where(e => !Args(e.Texto("es")).SequenceEqual(Args(e.Texto("en"))))
                .Select(e => e.Clave).ToList();
            Assert.AreEqual(0, distintas.Count, "Claves con argumentos distintos en es y en:\n" + string.Join("\n", distintas));
        }

        // ---- 3. Texto visible en el marcado ----

        private static readonly Regex Letra = new Regex(@"[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]");

        // Quita lo que no es texto visible del marcado: comentarios, bloques de codigo,
        // scripts, estilos y el <title> (lo reemplaza ClaveTitulo).
        private static string SoloMarcado(string texto)
        {
            texto = Regex.Replace(texto, @"<%--.*?--%>", " ", RegexOptions.Singleline);
            texto = Regex.Replace(texto, @"<!--.*?-->", " ", RegexOptions.Singleline);
            texto = Regex.Replace(texto, @"<%.*?%>", "\u0001", RegexOptions.Singleline);
            texto = Regex.Replace(texto, @"<script\b.*?</script>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            texto = Regex.Replace(texto, @"<style\b.*?</style>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            texto = Regex.Replace(texto, @"<title\b.*?</title>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            return texto;
        }

        // Atributo visible -> atributo que lo traduce.
        private static readonly (string atributo, string traduccion)[] AtributosVisibles =
        {
            ("Text", "data-i18n"), ("ErrorMessage", "data-i18n"), ("HeaderText", "AccessibleHeaderText"),
            ("placeholder", "data-i18n-placeholder"), ("aria-label", "data-i18n-aria"),
            ("ToolTip", null), ("title", null), ("AlternateText", null), ("alt", null),
        };

        private static string Atributo(string etiqueta, string nombre)
        {
            var m = Regex.Match(etiqueta, @"(?<![\w-])" + Regex.Escape(nombre) + @"\s*=\s*(""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase);
            return m.Success ? (m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value) : null;
        }

        private static bool Visible(string valor) =>
            valor != null && valor.IndexOf('\u0001') < 0 && !valor.TrimStart().StartsWith("<")
            && !Excepciones.Contains(valor.Trim())
            // Las plantillas del grafico (#VALX, #LEGENDTEXT...) no son texto.
            && Letra.IsMatch(Regex.Replace(valor, @"#[A-Z]+", ""));

        internal static List<string> TextosFijosEnMarcado()
        {
            var problemas = new List<string>();
            foreach (var f in Archivos("CotizadorSeguros.GUI", "*.aspx", "*.Master", "*.ascx"))
            {
                var marcado = SoloMarcado(File.ReadAllText(f));
                var nombre = Relativo(f);

                // Texto entre etiquetas.
                // Si la etiqueta que lo abre tiene data-i18n (ListItem, Label con el texto
                // adentro), lo reemplaza la traduccion.
                foreach (Match m in Regex.Matches(marcado, @"(<[^<>]*>)([^<>]+)<"))
                {
                    var t = System.Net.WebUtility.HtmlDecode(m.Groups[2].Value).Trim();
                    var abre = m.Groups[1].Value;
                    if (!abre.StartsWith("</") && Atributo(abre, "data-i18n") != null) continue;
                    if (Visible(t)) problemas.Add($"{nombre}: texto \"{t}\"");
                }

                // Atributos visibles sin su clave.
                foreach (Match m in Regex.Matches(marcado, @"<[A-Za-z][\w:.-]*\b[^<>]*>", RegexOptions.Singleline))
                {
                    var etiqueta = m.Value;
                    if (etiqueta.StartsWith("<%")) continue;
                    foreach (var (atributo, traduccion) in AtributosVisibles)
                    {
                        var valor = Atributo(etiqueta, atributo);
                        if (!Visible(valor)) continue;
                        if (traduccion != null && Atributo(etiqueta, traduccion) != null) continue;
                        problemas.Add($"{nombre}: {atributo}=\"{valor}\" sin {traduccion ?? "clave"}");
                    }
                }
            }
            return problemas;
        }

        [TestMethod]
        public void RF10_LosAspxNoTienenTextoVisibleFueraDeUnaClave()
        {
            var problemas = TextosFijosEnMarcado();
            Assert.AreEqual(0, problemas.Count, "Texto visible sin clave de traduccion:\n" + string.Join("\n", problemas));
        }

        // ---- 4. Textos fijos en el codigo ----

        [TestMethod]
        public void RF10_ElCodigoDeLaGuiNoAsignaTextosFijos()
        {
            var rx = new Regex(@"\.(Text|ToolTip|ErrorMessage|HeaderText|AlternateText)\s*=\s*""([^""]*)""");
            var rxItem = new Regex(@"new\s+ListItem\(\s*""([^""]*)""");
            var rxAttr = new Regex(@"Attributes\[""(?:title|aria-label|placeholder|data-mostrar|data-ocultar)""\]\s*=\s*""([^""]*)""");
            var problemas = new List<string>();
            foreach (var f in Archivos("CotizadorSeguros.GUI", "*.cs"))
            {
                var texto = File.ReadAllText(f);
                foreach (Match m in rx.Matches(texto))
                    if (Visible(m.Groups[2].Value)) problemas.Add($"{Relativo(f)}: {m.Value}");
                foreach (Match m in rxItem.Matches(texto))
                    if (Visible(m.Groups[1].Value)) problemas.Add($"{Relativo(f)}: {m.Value}");
                foreach (Match m in rxAttr.Matches(texto))
                    if (Visible(m.Groups[1].Value)) problemas.Add($"{Relativo(f)}: {m.Value}");
            }
            Assert.AreEqual(0, problemas.Count, "Textos fijos en la GUI:\n" + string.Join("\n", problemas));
        }

        [TestMethod]
        public void RF10_LaBoNoArmaMensajesDeErrorSinClave()
        {
            // Las excepciones de negocio llegan a la pantalla: su texto sale de una clave.
            var rx = new Regex(@"new\s+Excepcion\w*\(\s*(\$?""[^""]*"")");
            var problemas = new List<string>();
            foreach (var f in Archivos("CotizadorSeguros.BO", "*.cs"))
                foreach (Match m in rx.Matches(File.ReadAllText(f)))
                    if (Letra.IsMatch(m.Groups[1].Value)) problemas.Add($"{Relativo(f)}: {m.Value}");
            Assert.AreEqual(0, problemas.Count, "Excepciones de negocio con texto fijo:\n" + string.Join("\n", problemas));
        }

        // La regla 3 detecta un texto nuevo sin clave (para que no pase vacia).
        [TestMethod]
        public void RF10_LaAuditoriaDetectaUnTextoSinClave()
        {
            Assert.IsTrue(Visible("Guardar"));
            Assert.IsFalse(Visible("InsurMaster"));
            var marcado = SoloMarcado("<p>Hola <%: Algo %></p><asp:Label Text=\"Fijo\" runat=\"server\" /><!-- nota -->");
            StringAssert.Contains(marcado, "Hola");
            Assert.IsNull(Atributo("<asp:Label Text=\"Fijo\" runat=\"server\" />", "data-i18n"));
        }
    }
}
