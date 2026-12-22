using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CotizadorSeguros.BO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Script 009 sobre una base "de antes": deja la base como la crea el DDL, es
    // idempotente y la verificacion de integridad no da diferencias.
    [TestClass]
    public class Migracion009Tests
    {
        private static void CorrerScript009()
        {
            var script = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "009_seguridad_intentos_chatbot.sql"));
            foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline))
                if (!string.IsNullOrWhiteSpace(lote) && !lote.Contains("USE CotizadorSeguros")) Sql(lote);
        }

        // Deshace en la base de prueba lo que agrega el 009, sellando como lo haria la app.
        private static void VolverAntesDel009()
        {
            Sql(@"DROP TABLE IntentoLogin;
                  DROP TABLE BloqueoIp;
                  DROP TABLE ChatbotRespuesta;
                  DROP FUNCTION dbo.fn_HashIp;
                  DELETE FROM DigitoVerificador WHERE Tabla IN ('IntentoLogin', 'BloqueoIp', 'ChatbotRespuesta');");
            Sql(@"DELETE fh FROM FamiliaHijo fh JOIN Componente c ON c.Id = fh.HijoId WHERE c.Codigo IN ('BLOQUEAR_USUARIO', 'ABM_CHATBOT');
                  DELETE FROM Componente WHERE Codigo IN ('BLOQUEAR_USUARIO', 'ABM_CHATBOT');
                  ALTER TABLE Usuario DROP CONSTRAINT DF_Usuario_BloqueoManual;
                  ALTER TABLE Usuario DROP COLUMN BloqueoManual;");
            VerificadorIntegridad.RecalcularDVVSeguridad();

            // Los clientes de la semilla con su DNI anterior (9 digitos), sellados.
            PonerDni("31163703", "304567899");
            PonerDni("37843948", "201112222");
            VerificadorIntegridad.RecalcularDVVCliente();
        }

        private static void PonerDni(string actual, string anterior)
        {
            var c = new CotizadorSeguros.DAL.DAL_Cliente().ObtenerPorDni(actual);
            c.Dni = anterior;
            Sql($@"OPEN SYMMETRIC KEY ClaveInsurMaster DECRYPTION BY CERTIFICATE CertInsurMaster;
                   UPDATE Cliente SET Dni = ENCRYPTBYKEY(KEY_GUID('ClaveInsurMaster'), CONVERT(NVARCHAR(MAX), N'{anterior}')),
                          DniHash = dbo.fn_HashDni(N'{anterior}'), DVH = '{VerificadorIntegridad.CalcularDVH(c)}'
                   WHERE Id = {c.Id};
                   CLOSE SYMMETRIC KEY ClaveInsurMaster;");
        }

        // RF-05: los clientes de ejemplo de una base existente pasan a los DNI nuevos.
        [TestMethod]
        public void Script009_CambiaLosDniDeEjemplo() => Ejecutar(() =>
        {
            VolverAntesDel009();
            var dal = new CotizadorSeguros.DAL.DAL_Cliente();
            Assert.IsNotNull(dal.ObtenerPorDni("304567899"));

            CorrerScript009();

            Assert.IsNull(dal.ObtenerPorDni("304567899"));
            Assert.IsNull(dal.ObtenerPorDni("201112222"));
            Assert.AreEqual("Perez", dal.ObtenerPorDni("31163703").Apellido);
            Assert.AreEqual("Gonzalez", dal.ObtenerPorDni("37843948").Apellido);
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));
        });

        [TestMethod]
        public void Script009_SobreUnaBaseAnterior_QuedaComoLaNuevaYSinDiferencias() => Ejecutar(() =>
        {
            VolverAntesDel009();

            CorrerScript009();
            CorrerScript009();   // idempotente

            Assert.AreEqual(1, Contar("INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Usuario' AND COLUMN_NAME = 'BloqueoManual'"));
            Assert.AreEqual(1, Contar("sys.tables WHERE name = 'BloqueoIp'"));
            Assert.AreEqual(1, Contar("sys.tables WHERE name = 'ChatbotRespuesta'"));
            Assert.AreEqual("Administrador", (string)Sql(@"
                SELECT STRING_AGG(f.Nombre, ',') FROM FamiliaHijo fh
                JOIN Componente f ON f.Id = fh.FamiliaId
                JOIN Componente p ON p.Id = fh.HijoId
                WHERE p.Codigo = 'ABM_CHATBOT'"));
            Assert.AreEqual("Webmaster", (string)Sql(@"
                SELECT STRING_AGG(f.Nombre, ',') FROM FamiliaHijo fh
                JOIN Componente f ON f.Id = fh.FamiliaId
                JOIN Componente p ON p.Id = fh.HijoId
                WHERE p.Codigo = 'BLOQUEAR_USUARIO'"));
            Assert.AreEqual(0, Contar("sys.objects WHERE name LIKE 'tmp009%'"));
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

            // Y la app la sigue usando: el webmaster bloquea con la patente que puso el script.
            OperarComo("webmaster");
            new BO_Usuario().BloquearManual((int)Sql("SELECT Id FROM Usuario WHERE NombreUsuario = 'operador'"), "Prueba");
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));
        });

        // Sobre una tabla de permisos adulterada el script no recalcula (la daria por buena).
        [TestMethod]
        public void Script009_ConComponenteAdulterado_NoAgregaLaPatente() => Ejecutar(() =>
        {
            VolverAntesDel009();
            Sql("UPDATE Componente SET Nombre = Nombre + ' x' WHERE Codigo = 'COTIZAR'");
            Sql("UPDATE Componente SET DVH = 'adulterado' WHERE Codigo = 'COTIZAR'");

            Assert.ThrowsException<System.Data.SqlClient.SqlException>(() => CorrerScript009());
            Assert.AreEqual(0, Contar("Componente WHERE Codigo = 'BLOQUEAR_USUARIO'"));
        });
    }
}
