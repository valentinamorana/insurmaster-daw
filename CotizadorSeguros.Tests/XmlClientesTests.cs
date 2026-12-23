using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Importacion / exportacion XML de clientes. El import de un archivo valido
    // graba en la base, asi que aca se prueban el formato del export y los
    // rechazos que ocurren antes de tocar la base.
    [TestClass]
    public class XmlClientesTests
    {
        private static Cliente ClienteDePrueba(string dni, string nombre) => new Cliente
        {
            Dni = dni,
            Nombre = nombre,
            Apellido = "Perez",
            FechaNacimiento = new DateTime(1990, 5, 20),
            Email = nombre.ToLowerInvariant() + "@mail.com",
            Telefono = null,
            Direccion = "Calle 123",
            CodigoPostal = "CABA",
            CantidadSiniestros = 2,
            AntecedentesNegativos = true,
            Validado = false
        };

        private static Stream Texto(string xml) => new MemoryStream(Encoding.UTF8.GetBytes(xml));

        // ---- Export ----

        [TestMethod]
        public void Exportar_GeneraUnElementoClientePorCliente()
        {
            var salida = new MemoryStream();

            new BO_Cliente().ExportarXml(salida, new List<Cliente>
            {
                ClienteDePrueba("30111222", "Ana"),
                ClienteDePrueba("30111333", "Luis")
            });

            salida.Position = 0;
            var doc = XDocument.Load(salida);
            Assert.AreEqual("Clientes", doc.Root.Name.LocalName);
            Assert.AreEqual(2, doc.Root.Elements("Cliente").Count());
        }

        [TestMethod]
        public void Exportar_UsaFormatoInvarianteYCamposVaciosEnVezDeOmitidos()
        {
            var salida = new MemoryStream();

            new BO_Cliente().ExportarXml(salida, new[] { ClienteDePrueba("30111222", "Ana") });

            salida.Position = 0;
            var cliente = XDocument.Load(salida).Root.Element("Cliente");
            Assert.AreEqual("30111222", (string)cliente.Element("Dni"));
            Assert.AreEqual("1990-05-20", (string)cliente.Element("FechaNacimiento"));
            Assert.AreEqual("true", (string)cliente.Element("AntecedentesNegativos"));
            Assert.AreEqual("false", (string)cliente.Element("Validado"));
            Assert.AreEqual("2", (string)cliente.Element("CantidadSiniestros"));
            Assert.IsNotNull(cliente.Element("Telefono"), "Un opcional vacio se exporta como elemento vacio");
            Assert.AreEqual("", (string)cliente.Element("Telefono"));
        }

        [TestMethod]
        public void Exportar_SinClientes_GeneraXmlValidoVacio()
        {
            var salida = new MemoryStream();

            new BO_Cliente().ExportarXml(salida, new List<Cliente>());

            salida.Position = 0;
            var doc = XDocument.Load(salida);
            Assert.AreEqual(0, doc.Root.Elements("Cliente").Count());
        }

        // ---- Import: rechazos ----
        // Se compara el mensaje, no solo el tipo: otra ExcepcionNegocio (por ejemplo
        // "faltan campos") haria pasar el test sin probar el rechazo que importa.
        // Sin base, el mensaje sale del texto de fabrica en espanol.

        private static void AssertRechaza(string xml, string claveError)
        {
            // Sin base no hay usuario con ABM_CLIENTE: se prueba la lectura del archivo, que
            // ImportarXml hace despues de controlar la patente (auditoria A-04).
            var ex = Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Cliente().ImportarXmlSinControlDePermiso(Texto(xml), null, out _));
            Assert.AreEqual(TraduccionesSemilla.TextoDeFabrica(claveError, null), ex.Message);
        }

        [TestMethod]
        public void Importar_ArchivoQueNoEsXml_Rechaza()
        {
            AssertRechaza("esto no es un xml", "ERR_CLIENTE_XML_INVALIDO");
        }

        [TestMethod]
        public void Importar_XmlDeOtraCosa_Rechaza()
        {
            AssertRechaza("<Polizas><Poliza/></Polizas>", "ERR_CLIENTE_XML_INVALIDO");
        }

        [TestMethod]
        public void Importar_SinClientes_Rechaza()
        {
            AssertRechaza("<Clientes></Clientes>", "ERR_CLIENTE_XML_VACIO");
        }

        [TestMethod]
        public void Importar_ConDtd_RechazaPorSeguridad()
        {
            // "Billion laughs": entidades anidadas que explotan en memoria.
            const string xml =
                "<?xml version=\"1.0\"?>" +
                "<!DOCTYPE Clientes [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>" +
                "<Clientes><Cliente><Nombre>&b;</Nombre></Cliente></Clientes>";

            // Con DTD prohibido el lector falla antes de deserializar: archivo invalido.
            AssertRechaza(xml, "ERR_CLIENTE_XML_INVALIDO");
        }
    }
}
