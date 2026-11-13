using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Los tests son unitarios: no usan base de datos. Algunas clases de la BO
    // (traducciones, bitacora) intentan leer la base como efecto secundario y
    // atrapan el error. Para que ningun test pueda escribir en la base real de
    // desarrollo (LocalDB), la conexion se apunta a un servidor inexistente
    // antes de que la DAL lea la variable INSURMASTER_DB.
    [TestClass]
    public class ConfiguracionTests
    {
        private const string ConexionInexistente =
            "Server=tcp:127.0.0.1,1;Database=SinBase;Integrated Security=True;Connect Timeout=1";

        [AssemblyInitialize]
        public static void Inicializar(TestContext _)
        {
            Environment.SetEnvironmentVariable("INSURMASTER_DB", ConexionInexistente);
        }

        [TestMethod]
        public void Conexion_ApuntaAUnServidorInexistente()
        {
            Assert.AreEqual(ConexionInexistente, Environment.GetEnvironmentVariable("INSURMASTER_DB"));
        }
    }
}
