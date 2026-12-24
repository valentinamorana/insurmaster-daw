using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-25: las constantes de CodigoPatente y las patentes de la semilla son las mismas.
    [TestClass]
    public class CodigoPatenteTests
    {
        private static List<string> Constantes() =>
            typeof(CodigoPatente).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(c => (string)c.GetRawConstantValue()).OrderBy(c => c, StringComparer.Ordinal).ToList();

        [TestMethod]
        public void A25_LasConstantesSonLasPatentesDeLaSemilla() => Ejecutar(() =>
        {
            var semilla = ((string)Sql("SELECT STRING_AGG(Codigo, ',') FROM Componente WHERE TipoComponente = 'Patente'"))
                .Split(',').OrderBy(c => c, StringComparer.Ordinal).ToList();
            var constantes = Constantes();
            Assert.AreEqual("", string.Join(", ", semilla.Except(constantes)), "Patentes de la semilla sin constante");
            Assert.AreEqual("", string.Join(", ", constantes.Except(semilla)), "Constantes que no son una patente de la semilla");
            Assert.AreEqual(semilla.Count, constantes.Count, "Sin repetidas");
        });

        [TestMethod]
        public void A25_LaBoYLaGuiNoRepitenLosCodigosComoTexto()
        {
            var raiz = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "CotizadorSeguros.sln"))) raiz = raiz.Parent;
            var literal = new Regex("\"(" + string.Join("|", Constantes()) + ")\"");
            var sueltos = new List<string>();
            foreach (var carpeta in new[] { "CotizadorSeguros.BO", "CotizadorSeguros.GUI" })
                foreach (var patron in new[] { "*.cs", "*.aspx", "*.ascx", "*.Master" })
                    foreach (var f in Directory.GetFiles(Path.Combine(raiz.FullName, carpeta), patron, SearchOption.AllDirectories)
                                               .Where(f => !f.Contains(@"\bin\") && !f.Contains(@"\obj\")))
                    {
                        var lineas = File.ReadAllLines(f);
                        for (var i = 0; i < lineas.Length; i++)
                            if (literal.IsMatch(lineas[i]) && !EsOtraCosa(lineas[i]))
                                sueltos.Add(Path.GetFileName(f) + ":" + (i + 1) + " " + lineas[i].Trim());
                    }
            Assert.AreEqual(0, sueltos.Count, "Usar CodigoPatente:\n" + string.Join("\n", sueltos));
        }

        // Dos codigos se llaman igual que otra cosa: el modulo de traducciones COTIZAR y las
        // respuestas EMITIR_POLIZA y COTIZAR del asistente (primera columna de la tabla).
        private static bool EsOtraCosa(string linea) =>
            linea.Contains("const string M = \"COTIZAR\"")
            || Regex.IsMatch(linea, "^\\s*\\{ \"(EMITIR_POLIZA|COTIZAR)\",\\s+\"[^\"]*\",\\s+CodigoPatente\\.\\w+ \\},");
    }
}
