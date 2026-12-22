using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // RF-09: controles de accesibilidad que se pueden revisar sin abrir el navegador.
    //  - Todo campo de un formulario tiene una etiqueta asociada.
    //  - Los botones de solo icono tienen un aria-label traducido.
    //  - Los colores de Site.css cumplen contraste 4.5:1 en modo claro y oscuro.
    [TestClass]
    public class AccesibilidadTests
    {
        private static string Raiz()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CotizadorSeguros.sln"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "No se encontro la carpeta de la solucion");
            return dir.FullName;
        }

        private static IEnumerable<string> Paginas() =>
            new[] { "*.aspx", "*.Master" }
                .SelectMany(p => Directory.GetFiles(Path.Combine(Raiz(), "CotizadorSeguros.GUI"), p, SearchOption.TopDirectoryOnly));

        // Sin comentarios de servidor (<%-- --%>) ni de HTML.
        private static string Marcado(string archivo) =>
            Regex.Replace(Regex.Replace(File.ReadAllText(archivo), @"<%--.*?--%>", "", RegexOptions.Singleline),
                          @"<!--.*?-->", "", RegexOptions.Singleline);

        private static string Atributo(string tag, string nombre)
        {
            var m = Regex.Match(tag, @"\s" + Regex.Escape(nombre) + @"\s*=\s*(""(?<v>[^""]*)""|'(?<v>[^']*)')", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups["v"].Value : null;
        }

        private static readonly Regex Tag = new Regex(@"<(?<tipo>asp:\w+|input|select|textarea|button|a)\b(?<attrs>(?:[^>""']|""[^""]*""|'[^']*')*)>", RegexOptions.IgnoreCase);

        [TestMethod]
        public void RF09_TodoCampoTieneEtiqueta()
        {
            var faltan = new List<string>();
            foreach (var archivo in Paginas())
            {
                var texto = Marcado(archivo);
                var asociados = new HashSet<string>(
                    Regex.Matches(texto, @"AssociatedControlID\s*=\s*""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value)
                    .Concat(Regex.Matches(texto, @"<label[^>]*\sfor\s*=\s*""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value)));

                foreach (Match m in Tag.Matches(texto))
                {
                    var tipo = m.Groups["tipo"].Value.ToLowerInvariant();
                    var tag = m.Value;
                    var esCampo = tipo == "asp:textbox" || tipo == "asp:dropdownlist" || tipo == "asp:listbox" || tipo == "asp:fileupload"
                                  || tipo == "select" || tipo == "textarea"
                                  || (tipo == "input" && !Regex.IsMatch(Atributo(tag, "type") ?? "text", "^(hidden|submit|button|image|reset)$", RegexOptions.IgnoreCase));
                    if (!esCampo) continue;
                    var id = Atributo(tag, "ID") ?? Atributo(tag, "id");
                    if (id != null && asociados.Contains(id)) continue;
                    if (Atributo(tag, "aria-labelledby") != null) continue;
                    if (Atributo(tag, "aria-label") != null && Atributo(tag, "data-i18n-aria") != null) continue;
                    faltan.Add(Path.GetFileName(archivo) + ": " + (id ?? tag));
                }
            }
            Assert.AreEqual(0, faltan.Count, "Campos sin etiqueta (Label con AssociatedControlID, o aria-label con data-i18n-aria):\n" + string.Join("\n", faltan));
        }

        // Un boton o link sin texto visible (solo icono, o btn-close) necesita un nombre
        // para el lector de pantalla, y ese nombre se traduce como el resto.
        [TestMethod]
        public void RF09_LosBotonesDeSoloIconoTienenAriaLabelTraducido()
        {
            var faltan = new List<string>();
            foreach (var archivo in Paginas())
            {
                var texto = Marcado(archivo);
                foreach (Match m in Tag.Matches(texto))
                {
                    var tipo = m.Groups["tipo"].Value.ToLowerInvariant();
                    if (tipo != "asp:hyperlink" && tipo != "asp:linkbutton" && tipo != "asp:button" && tipo != "button" && tipo != "a") continue;
                    var tag = m.Value;
                    var css = (Atributo(tag, "CssClass") ?? Atributo(tag, "class") ?? "");
                    if (!Regex.IsMatch(css, @"\bbtn(-close)?\b")) continue;
                    if (Atributo(tag, "Text") != null || Atributo(tag, "data-i18n") != null) continue;

                    // Contenido entre la apertura y el cierre (si no se cierra en el mismo tag).
                    var contenido = "";
                    if (!tag.EndsWith("/>"))
                    {
                        var cierre = "</" + m.Groups["tipo"].Value + ">";
                        var fin = texto.IndexOf(cierre, m.Index + m.Length, StringComparison.OrdinalIgnoreCase);
                        if (fin > 0) contenido = texto.Substring(m.Index + m.Length, fin - m.Index - m.Length);
                    }
                    var conTexto = Regex.IsMatch(contenido, @"data-i18n\s*=|Text\s*=|<%[:=#]");
                    if (conTexto) continue;
                    if (Atributo(tag, "aria-label") != null && Atributo(tag, "data-i18n-aria") != null) continue;
                    if (Atributo(tag, "aria-labelledby") != null) continue;
                    faltan.Add(Path.GetFileName(archivo) + ": " + (Atributo(tag, "ID") ?? tag));
                }
            }
            Assert.AreEqual(0, faltan.Count, "Botones sin texto ni aria-label traducido:\n" + string.Join("\n", faltan));
        }

        // ---- Contraste (WCAG 2.1, 1.4.3: 4.5:1 para texto normal) ----

        private static double Luminancia(string hex)
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 3) hex = string.Concat(hex.Select(c => new string(c, 2)));
            double Canal(int i)
            {
                var c = int.Parse(hex.Substring(i, 2), NumberStyles.HexNumber) / 255.0;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Canal(0) + 0.7152 * Canal(2) + 0.0722 * Canal(4);
        }

        public static double Contraste(string a, string b)
        {
            var la = Luminancia(a); var lb = Luminancia(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        private static Dictionary<string, string> Variables(string css, string selector)
        {
            var bloque = Regex.Match(css, Regex.Escape(selector) + @"\s*\{(?<c>[^}]*)\}");
            Assert.IsTrue(bloque.Success, "No esta el bloque " + selector + " en Site.css");
            return Regex.Matches(bloque.Groups["c"].Value, @"(--[\w-]+)\s*:\s*(#[0-9a-fA-F]{3,6})\s*;")
                        .Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        }

        [TestMethod]
        public void RF09_ContrasteMinimoEnModoClaroYOscuro()
        {
            var css = File.ReadAllText(Path.Combine(Raiz(), @"CotizadorSeguros.GUI\Content\Site.css"));
            var claro = Variables(css, ":root");
            var oscuro = new Dictionary<string, string>(claro);
            foreach (var kv in Variables(css, "[data-bs-theme=\"dark\"]")) oscuro[kv.Key] = kv.Value;

            // Texto sobre fondo: los pares que usa la interfaz.
            var pares = new[]
            {
                new[] { "--im-texto", "--im-superficie" },
                new[] { "--im-texto", "--im-fondo" },
                new[] { "--im-texto-suave", "--im-superficie" },
                new[] { "--im-texto-suave", "--im-fondo" },
                new[] { "--im-acento-texto", "--im-superficie" },
                new[] { "--im-acento-texto", "--im-fondo" },
                new[] { "--im-acento-texto", "--im-acento-claro" },
                new[] { "--im-texto", "--im-acento-claro" },
                new[] { "--bs-link-color", "--im-superficie" },
                new[] { "--bs-link-color", "--im-fondo" },
                // Etiquetas de estado (D-01) y etiqueta de acento.
                new[] { "--im-estado-verde-texto", "--im-estado-verde-fondo" },
                new[] { "--im-estado-azul-texto", "--im-estado-azul-fondo" },
                new[] { "--im-estado-gris-texto", "--im-estado-gris-fondo" },
                new[] { "--im-estado-ambar-texto", "--im-estado-ambar-fondo" },
                new[] { "--im-estado-rojo-texto", "--im-estado-rojo-fondo" },
                new[] { "--bs-primary-text-emphasis", "--bs-primary-bg-subtle" },
            };
            var informe = new List<string>();
            var fallan = new List<string>();
            foreach (var modo in new[] { Tuple.Create("claro", claro), Tuple.Create("oscuro", oscuro) })
            {
                foreach (var p in pares)
                {
                    var r = Contraste(modo.Item2[p[0]], modo.Item2[p[1]]);
                    var linea = $"{modo.Item1}: {p[0]} {modo.Item2[p[0]]} sobre {p[1]} {modo.Item2[p[1]]} = {r:0.00}:1";
                    informe.Add(linea);
                    if (r < 4.5) fallan.Add(linea);
                }
                // Botones: texto blanco sobre el bordo (igual en los dos modos).
                var boton = Contraste("#ffffff", modo.Item2["--im-acento"]);
                informe.Add($"{modo.Item1}: blanco sobre --im-acento {modo.Item2["--im-acento"]} = {boton:0.00}:1");
                if (boton < 4.5) fallan.Add("boton " + modo.Item1);
            }
            Console.WriteLine(string.Join(Environment.NewLine, informe));
            Assert.AreEqual(0, fallan.Count, "Contraste menor a 4.5:1:\n" + string.Join("\n", fallan));
        }

        [TestMethod]
        public void RF09_ContrasteSeCalculaComoWcag()
        {
            Assert.AreEqual(21.0, Contraste("#000", "#fff"), 0.01);
            Assert.AreEqual(4.54, Contraste("#767676", "#ffffff"), 0.01);
            Assert.AreEqual(1.0, Contraste("#8b1e2d", "#8b1e2d"), 0.001);
        }
    }
}
