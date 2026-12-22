using System;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // RF-02: registro y consulta de los intentos de login.
    [TestClass]
    public class IntentosLoginTests
    {
        private static void SinDiferencias() =>
            Assert.AreEqual("", string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase)));

        // Los intentos del usuario, del mas viejo al mas nuevo (consultados como webmaster).
        private static IntentoLogin[] IntentosDe(string usuario)
        {
            OperarComo("webmaster");
            var id = (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");
            return new BO_IntentoLogin().Listar(new FiltroIntentoLogin { UsuarioId = id, TamanioPagina = 100 })
                                        .Intentos.OrderBy(i => i.Id).ToArray();
        }

        [TestMethod]
        public void RF02_TresContrasenasMalas_TresIntentosNumeradosYElCuartoEsUsuarioBloqueado() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            DesdeIp("10.1.1.1");
            for (var i = 0; i < 3; i++) new BO_Usuario().IniciarSesion("operador", "mal-" + i);
            DesdeIp("10.1.1.1");
            new BO_Usuario().IniciarSesion("operador", clave);   // la correcta, pero ya esta bloqueado

            var intentos = IntentosDe("operador");
            Assert.AreEqual(4, intentos.Length);
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(MotivoIntentoLogin.ContrasenaIncorrecta, intentos[i].Motivo);
                Assert.AreEqual(i + 1, intentos[i].NumeroIntento);
                Assert.IsFalse(intentos[i].Exitoso);
                Assert.AreEqual("operador", intentos[i].NombreIngresado);
                Assert.AreEqual("10.1.1.1", intentos[i].Ip);
            }
            Assert.AreEqual(MotivoIntentoLogin.UsuarioBloqueado, intentos[3].Motivo);
            Assert.IsNull(intentos[3].NumeroIntento);
            SinDiferencias();
        });

        [TestMethod]
        public void RF02_LoginExitoso_QuedaComoExitoso() => Ejecutar(() =>
        {
            var clave = FijarClave("supervisor");
            Assert.IsTrue(new BO_Usuario().IniciarSesion("supervisor", clave).Exito);

            var intentos = IntentosDe("supervisor");
            Assert.AreEqual(1, intentos.Length);
            Assert.AreEqual(MotivoIntentoLogin.Exitoso, intentos[0].Motivo);
            Assert.IsTrue(intentos[0].Exitoso);
            SinDiferencias();
        });

        [TestMethod]
        public void RF02_CadaRamaDelLoginRegistraSuMotivo() => Ejecutar(() =>
        {
            FijarClave("operador2");
            new BO_Usuario().IniciarSesion("", "x");
            new BO_Usuario().IniciarSesion("nadie-con-este-nombre", "x");
            Sql("UPDATE Usuario SET Activo = 0 WHERE NombreUsuario = 'operador2'");
            new BO_Usuario().IniciarSesion("operador2", "x");

            OperarComo("webmaster");
            var motivos = new BO_IntentoLogin().Listar(new FiltroIntentoLogin { TamanioPagina = 100 })
                                               .Intentos.OrderBy(i => i.Id).Select(i => i.Motivo).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                MotivoIntentoLogin.CredencialesVacias, MotivoIntentoLogin.UsuarioInexistente, MotivoIntentoLogin.UsuarioInactivo
            }, motivos);
        });

        [TestMethod]
        public void RF02_FilaDeUsuarioAlterada_SeRegistraComoFilaAlterada() => Ejecutar(() =>
        {
            Sql("UPDATE Usuario SET DVH = 'adulterado' WHERE NombreUsuario = 'operador'");
            new BO_Usuario().IniciarSesion("operador", "x");

            var intentos = IntentosDe("operador");
            Assert.AreEqual(MotivoIntentoLogin.FilaAlterada, intentos.Single().Motivo);
        });

        // Lo que se escribio y la IP van cifrados; IpHash permite agrupar sin descifrar.
        [TestMethod]
        public void RF02_NombreEIpCifradosYConHash() => Ejecutar(() =>
        {
            DesdeIp("10.2.2.2");
            new BO_Usuario().IniciarSesion("operador", "x");
            DesdeIp("10.2.2.2");
            new BO_Usuario().IniciarSesion("supervisor", "x");

            Assert.AreEqual(0, Contar("IntentoLogin WHERE CAST(NombreIngresado AS VARBINARY(MAX)) = CAST(N'operador' AS VARBINARY(MAX))"));
            Assert.AreEqual(0, Contar("IntentoLogin WHERE CAST(Ip AS VARBINARY(MAX)) = CAST(N'10.2.2.2' AS VARBINARY(MAX))"));
            Assert.AreEqual(1, (int)Sql("SELECT COUNT(DISTINCT IpHash) FROM IntentoLogin"));
            Assert.AreEqual(2, Contar("IntentoLogin WHERE IpHash = dbo.fn_HashIp(N'10.2.2.2')"));
        });

        [TestMethod]
        public void RF02_TotalesPorUsuarioYFiltros() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            new BO_Usuario().IniciarSesion("operador", "mal");
            new BO_Usuario().IniciarSesion("operador", clave);
            new BO_Usuario().IniciarSesion("no-existe", "x");
            new BO_Usuario().IniciarSesion("no-existe", "y");

            OperarComo("webmaster");
            var bo = new BO_IntentoLogin();
            var totales = bo.TotalesPorUsuario(new FiltroIntentoLogin { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(1) });
            var op = totales.Single(t => t.Usuario == "operador");
            Assert.AreEqual(2, op.Total);
            Assert.AreEqual(1, op.Exitosos);
            Assert.AreEqual(1, op.Fallidos);
            var desconocido = totales.Single(t => t.Usuario == "no-existe");
            Assert.IsNull(desconocido.UsuarioId);
            Assert.AreEqual(2, desconocido.Fallidos);

            Assert.AreEqual(3, bo.Listar(new FiltroIntentoLogin { Exitoso = false }).Total);
            Assert.AreEqual(2, bo.Listar(new FiltroIntentoLogin { Motivo = MotivoIntentoLogin.UsuarioInexistente }).Total);
            Assert.AreEqual(0, bo.Listar(new FiltroIntentoLogin { Desde = DateTime.Today.AddDays(1) }).Total);
            Assert.ThrowsException<ExcepcionNegocio>(() =>
                bo.Listar(new FiltroIntentoLogin { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(-1) }));
        });

        [TestMethod]
        public void RF02_LaConsultaPideLaPatenteEnLaBO() => Ejecutar(() =>
        {
            OperarComo("admin");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_IntentoLogin().Listar(new FiltroIntentoLogin()));
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_IntentoLogin().ExportarPdf(new FiltroIntentoLogin()));
        });

        [TestMethod]
        public void RF02_ExportaPdf() => Ejecutar(() =>
        {
            new BO_Usuario().IniciarSesion("operador", "mal");
            OperarComo("webmaster");
            var pdf = new BO_IntentoLogin().ExportarPdf(new FiltroIntentoLogin { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(1) });
            Assert.IsTrue(pdf.Length > 1000);
            Assert.AreEqual("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
            SinDiferencias();
        });

        // Si no se puede registrar el intento, el login sigue como siempre.
        [TestMethod]
        public void RF02_SiFallaElRegistro_ElLoginNoSeInterrumpe() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            Sql("ALTER TABLE IntentoLogin WITH NOCHECK ADD CONSTRAINT CK_Prueba_SinAltas CHECK (Id < 0)");

            Assert.IsTrue(new BO_Usuario().IniciarSesion("operador", clave).Exito);
            Assert.IsFalse(new BO_Usuario().IniciarSesion("operador", "mal").Exito);
        });

        // El nombre ingresado se recorta (no se guarda un texto arbitrariamente largo).
        [TestMethod]
        public void RF02_NombreLargoSeRecorta() => Ejecutar(() =>
        {
            new BO_Usuario().IniciarSesion(new string('a', 500), "x");
            OperarComo("webmaster");
            var intento = new BO_IntentoLogin().Listar(new FiltroIntentoLogin()).Intentos.Single();
            Assert.AreEqual(CotizadorSeguros.DAL.DAL_IntentoLogin.MaxLargoNombre, intento.NombreIngresado.Length);
            SinDiferencias();
        });
    }
}
