using System;
using System.Reflection;
using CotizadorSeguros.DAL;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Los tests son unitarios: no usan base de datos. Algunas clases de la BO
    // (traducciones, bitacora) intentan leer o escribir la base como efecto
    // secundario y atrapan el error. Para que ningun test pueda tocar una base
    // real, la conexion apunta a un servidor inexistente:
    //  - test.runsettings carga INSURMASTER_DB al crear el proceso de tests
    //    (Visual Studio y dotnet test), antes de cualquier codigo.
    //  - AssemblyInitialize la vuelve a cargar por si se corre sin runsettings.
    // Conexion_LaDalUsaElServidorInexistente controla el valor que de verdad usa la DAL.
    [TestClass]
    public class ConfiguracionTests
    {
        private const string ConexionInexistente =
            "Server=tcp:127.0.0.1,1;Database=SinBase;Integrated Security=True;Connect Timeout=1";

        [AssemblyInitialize]
        public static void Inicializar(TestContext _)
        {
            Environment.SetEnvironmentVariable(BaseDAL.VariableConexion, ConexionInexistente);
        }

        [TestMethod]
        public void Conexion_LaDalUsaElServidorInexistente()
        {
            var campo = typeof(BaseDAL).GetField("CadenaConexion", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(campo, "BaseDAL.CadenaConexion cambio de nombre: actualizar este test.");

            Assert.AreEqual(ConexionInexistente, (string)campo.GetValue(null));
        }
    }
}
