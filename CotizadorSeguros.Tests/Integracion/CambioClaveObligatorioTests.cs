using System;
using System.IO;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Ajax;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // Auditoria A-01: los usuarios iniciales y los que crea un administrador tienen que
    // cambiar la contrasena en el primer ingreso. Los usuarios de demo existen solo en
    // Debug y solo ahi pueden saltear el cambio.
    [TestClass]
    public class CambioClaveObligatorioTests
    {
        private const string Script = "018_cambio_clave_obligatorio.sql";
        private const string ClaveNueva = "Otra.Clave2026";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        private static int IdDe(string usuario) => (int)Sql($"SELECT Id FROM Usuario WHERE NombreUsuario = '{usuario}'");

        private static bool Pendiente(string usuario) =>
            (bool)Sql($"SELECT DebeCambiarClave FROM Usuario WHERE NombreUsuario = '{usuario}'");

        private static int Eventos(string modulo, string texto) =>
            BO_Bitacora.ListarSinControlDePermiso(new FiltroBitacora { Modulo = modulo, TamanioPagina = 500 })
                .Eventos.Count(e => e.Descripcion.Contains(texto));

        private static int FamiliaId(string nombre) =>
            (int)Sql($"SELECT Id FROM Componente WHERE TipoComponente = 'Familia' AND Nombre = '{nombre}'");

        [TestMethod]
        public void A01_LosUsuariosDeDemoNacenConElCambioPendiente() => Ejecutar(() =>
        {
            Assert.AreEqual(5, Contar("Usuario WHERE DebeCambiarClave = 1"));
            Assert.AreEqual(0, Contar("Usuario WHERE DebeCambiarClave = 0"));
            Assert.AreEqual("", Diferencias(), "El DVH incluye la marca");

            var clave = FijarClave("operador");
            DesdeIp("192.0.2.30");
            var r = new BO_Usuario().IniciarSesion("operador", clave);
            Assert.IsTrue(r.Exito);
            Assert.IsTrue(r.Usuario.DebeCambiarClave, "La GUI lo lleva a CambiarClave.aspx");
        });

        [TestMethod]
        public void A01_PasarElPedidoACeroPorSqlLoDetectaElVerificador() => Ejecutar(() =>
        {
            Sql("UPDATE Usuario SET DebeCambiarClave = 0 WHERE NombreUsuario = 'operador'");
            var dif = VerificadorIntegridad.Verificar();
            Assert.IsTrue(dif.Any(d => d.Tabla == VerificadorIntegridad.TablaUsuario && d.Fila.StartsWith("#" + IdDe("operador") + " ")),
                Diferencias());
        });

        [TestMethod]
        public void A01_CambiarLaPropiaContrasenaApagaElPedido() => Ejecutar(() =>
        {
            var clave = FijarClave("operador");
            OperarComo("operador");
            new BO_Usuario().CambiarPasswordPropia(IdDe("operador"), clave, ClaveNueva);
            Assert.IsFalse(Pendiente("operador"));
            Assert.IsTrue(Pendiente("operador2"), "Solo el suyo");
            Assert.AreEqual(1, Eventos("Usuario", "cambio obligatorio del primer ingreso"));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A01_LaRecuperacionPorCorreoApagaElPedido() => Ejecutar(() =>
        {
            DesdeIp("192.0.2.31");
            var u = new DAL_Usuario().ObtenerPorId(IdDe("supervisor"));
            new BO_Usuario().GuardarPorRecuperacion(u, ClaveNueva);
            Assert.IsFalse(Pendiente("supervisor"));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A01_ElAltaYElCambioDeUnAdministradorLoPiden() => Ejecutar(() =>
        {
            OperarComo("admin");
            var bo = new BO_Usuario();
            var id = bo.Alta("vendedor", "vendedor@example.com", "Vendedor.2026", new[] { FamiliaId("Operador") });
            Assert.IsTrue(Pendiente("vendedor"), "Alta");
            Assert.IsFalse(BO_Usuario.PuedeSaltearCambioClave("vendedor"), "No es de demo");

            OperarComo("vendedor");
            bo.CambiarPasswordPropia(id, "Vendedor.2026", ClaveNueva);
            Assert.IsFalse(Pendiente("vendedor"));

            OperarComo("admin");
            bo.Modificar(id, "vendedor@example.com", null, new[] { FamiliaId("Operador") });
            Assert.IsFalse(Pendiente("vendedor"), "Sin contraseña nueva no cambia");
            bo.Modificar(id, "vendedor@example.com", "Puesta.Por1Admin", new[] { FamiliaId("Operador") });
            Assert.IsTrue(Pendiente("vendedor"), "Contraseña puesta por el administrador");

            // La propia, desde el ABM, no.
            Sql("UPDATE Usuario SET DebeCambiarClave = 0 WHERE NombreUsuario = 'admin'");
            VerificadorIntegridad.SellarUsuario(IdDe("admin"));
            bo.Modificar(IdDe("admin"), "admin@cotizador.com", "Propia.Del1Admin", new[] { FamiliaId("Administrador") });
            Assert.IsFalse(Pendiente("admin"));
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A01_UnUsuarioDeDemoLoSalteaUnaVez_YSoloElSuyo() => Ejecutar(() =>
        {
            Assert.IsTrue(BO_Usuario.PuedeSaltearCambioClave("supervisor"), "Las pruebas corren en Debug");
            OperarComo("supervisor");
            var bo = new BO_Usuario();
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.SaltearCambioClave(IdDe("operador")), "El de otro");
            Assert.IsTrue(Pendiente("operador"));

            bo.SaltearCambioClave(IdDe("supervisor"));
            Assert.IsFalse(Pendiente("supervisor"), "No se vuelve a pedir");
            Assert.AreEqual(1, Eventos("Usuario", "salteó el cambio obligatorio"));
            bo.SaltearCambioClave(IdDe("supervisor"));
            Assert.AreEqual(1, Eventos("Usuario", "salteó el cambio obligatorio"), "Ya estaba resuelto");
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A01_ConElCambioPendienteLosEndpointsAjaxNoAtienden() => Ejecutar(() =>
        {
            OperarComo("operador");
            foreach (var e in new EndpointAjax[] { new EndpointRenaper(), new EndpointVehiculosCliente(), new EndpointChatbot() })
            {
                var p = new PedidoAjax
                {
                    Metodo = "POST", EsXhr = true, SitioFetch = "same-origin", HaySesion = true, DebeCambiarClave = true,
                    TienePatente = BO_Usuario.ActorTienePatente,
                    Envios = _ => new System.Collections.Generic.List<DateTime>()
                };
                p.Formulario["mensaje"] = "hola";
                var r = e.Procesar(p);
                Assert.AreEqual(403, r.Estado, e.GetType().Name);
                CollectionAssert.Contains(r.Cuerpo.Values.ToList(), TraduccionesSemilla.TextoDeFabrica("AJAX_ERR_CAMBIAR_CLAVE", "es"), e.GetType().Name);
            }
        });

        // ---- Usuarios iniciales: Debug y Release ----

        [TestMethod]
        public void A01_UsuariosIniciales_EnDebugLosCincoDeDemo_EnReleaseSoloConLaVariable()
        {
            Assert.IsTrue(DatosSemilla.EsVersionDemo, "Las pruebas corren en Debug");
            var demo = DatosSemilla.UsuariosIniciales(true, null, out var aviso);
            CollectionAssert.AreEqual(DatosSemilla.UsuariosDemo, demo.Select(u => u.Nombre).ToArray());
            Assert.IsNull(aviso);

            Assert.AreEqual(0, DatosSemilla.UsuariosIniciales(false, null, out aviso).Count);
            StringAssert.Contains(aviso, DatosSemilla.VariableClaveInicial);
            Assert.AreEqual(0, DatosSemilla.UsuariosIniciales(false, "corta", out aviso).Count);
            StringAssert.Contains(aviso, "política");

            var release = DatosSemilla.UsuariosIniciales(false, ClaveNueva, out aviso);
            Assert.IsNull(aviso);
            CollectionAssert.AreEqual(new[] { "webmaster", "admin" }, release.Select(u => u.Nombre).ToArray());
            Assert.IsTrue(release.All(u => u.Clave == ClaveNueva));
            // Ninguna clave de demo en la version de produccion.
            Assert.IsFalse(release.Any(u => u.Clave.EndsWith("123!")));
        }

        // Una base nueva en Release: si el primer arranque no tenia la variable, las
        // familias ya estan y los usuarios se crean en el siguiente sin duplicarlas.
        [TestMethod]
        public void A01_EnRelease_SinVariableNoCreaUsuarios_YConLaVariableReusaLasFamilias() => Ejecutar(() =>
        {
            // Sin usuarios con esos nombres (no se pueden borrar: los referencian otras tablas).
            foreach (var n in new[] { "webmaster", "admin" })
            {
                var id = IdDe(n);
                Sql($"UPDATE Usuario SET NombreUsuario = 'viejo_{n}' WHERE Id = {id}");
                VerificadorIntegridad.SellarUsuario(id);
            }
            var usuarios = Contar("Usuario");
            var componentes = Contar("Componente");
            var vinculos = Contar("FamiliaHijo");

            ContextoUsuario.Configurar(null);
            Assert.AreEqual(0, DatosSemilla.SembrarUsuariosIniciales(false, null));
            Assert.AreEqual(usuarios, Contar("Usuario"));
            Assert.AreEqual(1, Eventos("Seguridad", DatosSemilla.VariableClaveInicial));

            Assert.AreEqual(2, DatosSemilla.SembrarUsuariosIniciales(false, ClaveNueva));
            Assert.AreEqual(usuarios + 2, Contar("Usuario"));
            Assert.AreEqual(componentes, Contar("Componente"), "Sin patentes ni familias nuevas");
            Assert.AreEqual(vinculos, Contar("FamiliaHijo"));
            Assert.IsTrue(Pendiente("webmaster") && Pendiente("admin"));
            Assert.AreEqual("", Diferencias());

            DesdeIp("192.0.2.32");
            var r = new BO_Usuario().IniciarSesion("admin", ClaveNueva);
            // La contrasena es correcta; el administrador sigue con el doble factor.
            Assert.IsTrue(r.Exito || r.RequiereSegundoPaso, r.MensajeError);
            Assert.AreEqual(1, Contar($"UsuarioComponente WHERE UsuarioId = {IdDe("admin")} AND ComponenteId = {FamiliaId("Administrador")}"));
            Assert.AreEqual(1, Contar($"UsuarioComponente WHERE UsuarioId = {IdDe("webmaster")} AND ComponenteId = {FamiliaId("Webmaster")}"));
        });

        // ---- Script 018 y la columna en una base existente ----

        [TestMethod]
        public void A01_El018DejaLaColumnaComoElDDL_YEsIdempotente() => Ejecutar(() =>
        {
            const string Definicion = @"SELECT CONCAT(c.is_nullable, '|', TYPE_NAME(c.user_type_id), '|', d.name, '|', d.definition)
                FROM sys.columns c JOIN sys.default_constraints d ON d.object_id = c.default_object_id
                WHERE c.object_id = OBJECT_ID('Usuario') AND c.name = 'DebeCambiarClave'";
            var ddl = (string)Sql(Definicion);
            Assert.AreEqual("0|bit|DF_Usuario_DebeCambiarClave|((0))", ddl);

            Sql("ALTER TABLE Usuario DROP CONSTRAINT DF_Usuario_DebeCambiarClave; ALTER TABLE Usuario DROP COLUMN DebeCambiarClave;");
            Migracion010Tests.CorrerScript(Script);
            Assert.AreEqual(ddl, (string)Sql(Definicion));
            Migracion010Tests.CorrerScript(Script);
            Assert.AreEqual(ddl, (string)Sql(Definicion));
            Assert.AreEqual(0, Contar("Usuario WHERE DebeCambiarClave = 1"), "No marca a los que ya estaban");
        });

        [TestMethod]
        public void A01_LaAppAgregaLaColumnaSiFalta() => Ejecutar(() =>
        {
            // Una base anterior al 018: nadie con el cambio pendiente y sin la columna.
            foreach (var id in new DAL_Usuario().Listar(incluirInactivos: true).Select(u => u.Id))
            {
                Sql($"UPDATE Usuario SET DebeCambiarClave = 0 WHERE Id = {id}");
                VerificadorIntegridad.SellarUsuario(id);
            }
            Sql("ALTER TABLE Usuario DROP CONSTRAINT DF_Usuario_DebeCambiarClave; ALTER TABLE Usuario DROP COLUMN DebeCambiarClave;");

            Assert.IsTrue(new DAL_Usuario().AsegurarColumnaCambioClave());
            Assert.IsFalse(new DAL_Usuario().AsegurarColumnaCambioClave());
            Assert.AreEqual(0, Contar("Usuario WHERE DebeCambiarClave = 1"));
            // Con la columna en 0 el DVH es el de antes: no hay que migrar nada.
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void A01_El018NoCorreSinEl017()
        {
            var texto = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Script));
            StringAssert.Contains(texto, "CK_Poliza_EstadoPago");
            StringAssert.Contains(texto, "SET NOEXEC ON");
            Assert.IsFalse(texto.IndexOf("CREATE TABLE", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
