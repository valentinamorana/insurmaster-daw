using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Ajax;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // A-01 (Renaper.ashx) y A-02 (VehiculosCliente.ashx): los controles de los
    // endpoints AJAX, probados sobre EndpointAjax (BO) con pedidos armados a mano,
    // igual que los arma ManejadorAjax con el request y la sesion.
    [TestClass]
    public class AjaxTests
    {
        private static string Fabrica(string clave, params object[] args) =>
            string.Format(TraduccionesSemilla.TextoDeFabrica(clave, "es"), args);

        // Un pedido valido de la sesion de "usuario": POST del propio sitio, con sus
        // patentes reales. Cada prueba cambia lo que quiere romper.
        private static PedidoAjax Pedido(string usuario, Dictionary<string, List<DateTime>> envios, params string[] datos)
        {
            if (usuario != null) OperarComo(usuario);
            var form = new NameValueCollection();
            for (int i = 0; i + 1 < datos.Length; i += 2) form[datos[i]] = datos[i + 1];
            return new PedidoAjax
            {
                Metodo = "POST",
                EsXhr = true,
                SitioFetch = "same-origin",
                HaySesion = usuario != null,
                TienePatente = BO_Usuario.ActorTienePatente,
                Formulario = form,
                Envios = clave =>
                {
                    if (!envios.TryGetValue(clave, out var lista)) envios[clave] = lista = new List<DateTime>();
                    return lista;
                }
            };
        }

        private static PedidoAjax Pedido(string usuario, params string[] datos) =>
            Pedido(usuario, new Dictionary<string, List<DateTime>>(), datos);

        private static string Mensaje(RespuestaAjax r) => (string)r.Cuerpo["mensaje"];

        private static int ConsultasEnBitacora() =>
            Contar("EventoBitacora WHERE Modulo = 'Clientes' AND TipoEvento = '" + TipoEventoBitacora.Sistema + "'");

        // ---------------- Controles comunes (los tres endpoints) ----------------

        private static IEnumerable<EndpointAjax> Endpoints() =>
            new EndpointAjax[] { new EndpointRenaper(), new EndpointVehiculosCliente(), new EndpointChatbot() };

        [TestMethod]
        public void Ajax_SinSesion_SeRechazaCon401() => Ejecutar(() =>
        {
            foreach (var e in Endpoints())
            {
                var p = Pedido("operador", "dni", "44123457", "clienteId", "1", "mensaje", "hola");
                p.HaySesion = false;
                Assert.AreEqual(401, e.Procesar(p).Estado, e.GetType().Name);
            }
        });

        // Auditoria A-05: con la integridad comprometida los endpoints no atienden, igual
        // que las paginas (Global.asax las manda a Mantenimiento). Aunque el usuario tenga
        // la patente: lo alterado pueden ser las patentes.
        [TestMethod]
        public void Ajax_IntegridadComprometida_SeRechazaCon503() => Ejecutar(() =>
        {
            Sql("UPDATE Usuario SET DVH = 'adulterado' WHERE Id = (SELECT MIN(Id) FROM Usuario)");
            Assert.IsTrue(VerificadorIntegridad.Verificar().Count > 0);
            foreach (var e in Endpoints())
            {
                var p = Pedido("operador", "dni", "44123457", "clienteId", "1", "mensaje", "hola");
                var r = e.Procesar(p);
                Assert.AreEqual(503, r.Estado, e.GetType().Name);
                var texto = r.Cuerpo.TryGetValue("mensaje", out var m) ? m : r.Cuerpo["texto"];
                Assert.AreEqual(Fabrica("AJAX_ERR_MANTENIMIENTO"), texto, e.GetType().Name);
            }
        });

        [TestMethod]
        public void Ajax_Get_SeRechaza() => Ejecutar(() =>
        {
            foreach (var e in Endpoints())
            {
                var p = Pedido("operador", "dni", "44123457", "clienteId", "1", "mensaje", "hola");
                p.Metodo = "GET";
                Assert.AreEqual(400, e.Procesar(p).Estado, e.GetType().Name);
            }
        });

        [TestMethod]
        public void Ajax_PedidoDeOtroSitio_SeRechaza() => Ejecutar(() =>
        {
            foreach (var e in Endpoints())
            {
                // Un formulario comun (sin X-Requested-With)...
                var p = Pedido("operador", "dni", "44123457", "clienteId", "1", "mensaje", "hola");
                p.EsXhr = false;
                Assert.AreEqual(400, e.Procesar(p).Estado, e.GetType().Name + " sin XHR");
                // ...o un fetch que el navegador marca como de otro sitio.
                p = Pedido("operador", "dni", "44123457", "clienteId", "1", "mensaje", "hola");
                p.SitioFetch = "cross-site";
                Assert.AreEqual(400, e.Procesar(p).Estado, e.GetType().Name + " cross-site");
            }
        });

        // ---------------- A-01: Renaper.ashx ----------------

        [TestMethod]
        public void A01_DniEncontrado_DevuelveSusDatosYQuedaEnLaBitacora() => Ejecutar(() =>
        {
            var antes = ConsultasEnBitacora();
            var r = new EndpointRenaper().Procesar(Pedido("operador", "dni", " 44123457 "));

            Assert.AreEqual(200, r.Estado);
            Assert.AreEqual("Verificada", r.Cuerpo["estado"]);
            Assert.AreEqual(true, r.Cuerpo["encontrado"]);
            Assert.AreEqual(false, r.Cuerpo["fallecido"]);
            Assert.AreEqual(Fabrica("CLIENTES_MSG_RENAPER_VERIFICADO"), Mensaje(r));
            var persona = BO.Identidad.PadronSimulado.Buscar("44123457");
            Assert.AreEqual(persona.Nombre, r.Cuerpo["nombre"]);
            Assert.AreEqual(persona.Apellido, r.Cuerpo["apellido"]);
            Assert.AreEqual(Formato.Fecha(persona.FechaNacimiento), r.Cuerpo["fechaNacimiento"]);
            Assert.AreEqual(Formato.TextoFecha(persona.FechaNacimiento), r.Cuerpo["fechaNacimientoCampo"]);
            Assert.AreEqual(antes + 1, ConsultasEnBitacora());
        });

        [TestMethod]
        public void A01_Dni64Millones_NoEncontrado() => Ejecutar(() =>
        {
            var r = new EndpointRenaper().Procesar(Pedido("operador", "dni", "64123456"));
            Assert.AreEqual(200, r.Estado);
            Assert.AreEqual("NoEncontrada", r.Cuerpo["estado"]);
            Assert.AreEqual(false, r.Cuerpo["encontrado"]);
            Assert.AreEqual("", r.Cuerpo["nombre"]);
            Assert.AreEqual(Fabrica("CLIENTES_MSG_RENAPER_NO_ENCONTRADO"), Mensaje(r));
        });

        [TestMethod]
        public void A01_DniInvalido_ErrorControladoSinConsultar() => Ejecutar(() =>
        {
            var antes = ConsultasEnBitacora();
            foreach (var dni in new[] { "1234567", "12345678901", "44.123.457", "44123457a", "<script>" })
            {
                var r = new EndpointRenaper().Procesar(Pedido("operador", "dni", dni));
                Assert.AreEqual(400, r.Estado, dni);
                Assert.AreEqual(true, r.Cuerpo["error"], dni);
                Assert.AreEqual(Fabrica("CLIENTES_VAL_DNI_FORMATO"), Mensaje(r), dni);
            }
            var vacio = new EndpointRenaper().Procesar(Pedido("operador", "dni", ""));
            Assert.AreEqual(400, vacio.Estado);
            Assert.AreEqual(Fabrica("CLIENTES_MSG_RENAPER_SIN_DNI"), Mensaje(vacio));
            Assert.AreEqual(antes, ConsultasEnBitacora(), "un DNI invalido no llega al padron");
        });

        [TestMethod]
        public void A01_SinLaPatente_SeRechazaEnLaPaginaYEnLaBO() => Ejecutar(() =>
        {
            // El webmaster no tiene ABM_CLIENTE: lo frena el control de la "pagina"...
            var r = new EndpointRenaper().Procesar(Pedido("webmaster", "dni", "44123457"));
            Assert.AreEqual(403, r.Estado);
            Assert.AreEqual(Fabrica("ERR_SIN_PERMISO"), Mensaje(r));

            // ...y si ese control fallara, la BO lo repite con el usuario actual.
            var p = Pedido("webmaster", "dni", "44123457");
            p.TienePatente = _ => true;
            Assert.AreEqual(403, new EndpointRenaper().Procesar(p).Estado);
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Cliente().ConsultarIdentidad("44123457", out _));
        });

        [TestMethod]
        public void A01_MasDe20ConsultasPorMinuto_SeRechazan() => Ejecutar(() =>
        {
            var envios = new Dictionary<string, List<DateTime>>();
            var t0 = DateTime.Now;
            for (int i = 0; i < EndpointRenaper.Maximo; i++)
            {
                var p = Pedido("operador", envios, "dni", (44000001 + i).ToString());
                p.Ahora = t0.AddSeconds(i);
                Assert.AreEqual(200, new EndpointRenaper().Procesar(p).Estado, "consulta " + (i + 1));
            }
            var otra = Pedido("operador", envios, "dni", "44123457");
            otra.Ahora = t0.AddSeconds(30);
            var r = new EndpointRenaper().Procesar(otra);
            Assert.AreEqual(429, r.Estado);
            Assert.AreEqual(Fabrica("AJAX_ERR_LIMITE"), Mensaje(r));

            // Pasado el minuto, vuelve a responder.
            otra.Ahora = t0.AddSeconds(61);
            Assert.AreEqual(200, new EndpointRenaper().Procesar(otra).Estado);
        });

        // El resultado del navegador no valida a nadie: al guardar, la BO consulta.
        [TestMethod]
        public void A01_AlGuardar_LaBOVuelveAConsultarYDecideValidado() => Ejecutar(() =>
        {
            OperarComo("operador");
            var bo = new BO_Cliente();
            var zona = new BO_FactorRiesgo().ListarPorTipo(TipoFactor.Zona).First().Clave;

            // Llega marcado como validado (como si el navegador lo dijera) con un DNI
            // que el padron no tiene: queda sin validar.
            var c = new Cliente
            {
                Dni = "64123456", Nombre = "Ana", Apellido = "Prueba", FechaNacimiento = new DateTime(1990, 5, 10),
                CodigoPostal = zona, Validado = true
            };
            var id = bo.Guardar(c, null, out var identidad);
            Assert.AreEqual(ResultadoIdentidad.NoEncontrada, identidad);
            Assert.IsFalse(bo.ObtenerPorId(id).Validado);

            // Con un DNI que el padron confirma, la BO lo valida.
            var guardado = bo.ObtenerPorId(id);
            guardado.Dni = "44123457";
            guardado.Validado = false;
            bo.Guardar(guardado, Concurrencia.Version(guardado), out identidad);
            Assert.AreEqual(ResultadoIdentidad.Verificada, identidad);
            Assert.IsTrue(bo.ObtenerPorId(id).Validado);

            // Sin la patente, la BO no guarda.
            OperarComo("webmaster");
            var otro = new Cliente
            {
                Dni = "44123458", Nombre = "Eva", Apellido = "Prueba", FechaNacimiento = new DateTime(1990, 5, 10),
                CodigoPostal = zona
            };
            Assert.ThrowsException<ExcepcionNegocio>(() => bo.Guardar(otro, null, out _));
        });

        // ---------------- A-02: VehiculosCliente.ashx ----------------

        private static int ClienteConVehiculos(int distintoDe = 0) =>
            (int)Sql("SELECT TOP 1 ClienteId FROM Vehiculo WHERE Activo = 1 AND ClienteId <> " + distintoDe +
                     " GROUP BY ClienteId ORDER BY ClienteId");

        [TestMethod]
        public void A02_DevuelveSoloLosVehiculosActivosDelClientePedido() => Ejecutar(() =>
        {
            var a = ClienteConVehiculos();
            var b = ClienteConVehiculos(a);
            var r = new EndpointVehiculosCliente().Procesar(Pedido("operador", "clienteId", a.ToString()));

            Assert.AreEqual(200, r.Estado);
            var vehiculos = (List<Dictionary<string, object>>)r.Cuerpo["vehiculos"];
            Assert.AreEqual(Contar("Vehiculo WHERE Activo = 1 AND ClienteId = " + a), vehiculos.Count);
            foreach (var v in vehiculos)
            {
                Assert.AreEqual(a, (int)Sql("SELECT ClienteId FROM Vehiculo WHERE Id = " + v["id"]), "vehiculo " + v["id"]);
                foreach (var campo in new[] { "patente", "marca", "modelo", "anio", "tipo", "texto" })
                    Assert.IsTrue(v.ContainsKey(campo), campo);
            }
            var deB = (int)Sql("SELECT TOP 1 Id FROM Vehiculo WHERE Activo = 1 AND ClienteId = " + b);
            Assert.IsFalse(vehiculos.Any(v => (int)v["id"] == deB), "no aparecen vehiculos de otro cliente");
            Assert.AreEqual(Fabrica("COTIZAR_MSG_VEHICULOS_CARGADOS", vehiculos.Count), Mensaje(r));
        });

        [TestMethod]
        public void A02_ElVehiculoDadoDeBaja_NoSeDevuelve() => Ejecutar(() =>
        {
            var a = ClienteConVehiculos();
            var antes = Contar("Vehiculo WHERE Activo = 1 AND ClienteId = " + a);
            var id = (int)Sql("SELECT TOP 1 Id FROM Vehiculo WHERE Activo = 1 AND ClienteId = " + a);
            // Baja por fuera (el vehiculo puede estar en una poliza vigente).
            Sql("UPDATE Vehiculo SET Activo = 0 WHERE Id = " + id);

            var r = new EndpointVehiculosCliente().Procesar(Pedido("operador", "clienteId", a.ToString()));
            var vehiculos = (List<Dictionary<string, object>>)r.Cuerpo["vehiculos"];
            Assert.AreEqual(antes - 1, vehiculos.Count);
            Assert.IsFalse(vehiculos.Any(v => (int)v["id"] == id));
        });

        [TestMethod]
        public void A02_ClienteSinVehiculosOInexistente_ListaVaciaConMensaje() => Ejecutar(() =>
        {
            var r = new EndpointVehiculosCliente().Procesar(Pedido("operador", "clienteId", "999999"));
            Assert.AreEqual(200, r.Estado);
            Assert.AreEqual(0, ((List<Dictionary<string, object>>)r.Cuerpo["vehiculos"]).Count);
            Assert.AreEqual(Fabrica("COTIZAR_LBL_SIN_VEHICULOS"), Mensaje(r));
        });

        [TestMethod]
        public void A02_ClienteInvalido_ErrorControlado() => Ejecutar(() =>
        {
            foreach (var valor in new[] { "", "0", "-1", "abc", "1 OR 1=1", "99999999999" })
            {
                var r = new EndpointVehiculosCliente().Procesar(Pedido("operador", "clienteId", valor));
                Assert.AreEqual(400, r.Estado, valor);
                Assert.AreEqual(Fabrica("COTIZAR_VAL_CLIENTE"), Mensaje(r), valor);
            }
        });

        [TestMethod]
        public void A02_SinLaPatente_SeRechazaEnLaPaginaYEnLaBO() => Ejecutar(() =>
        {
            var a = ClienteConVehiculos().ToString();
            Assert.AreEqual(403, new EndpointVehiculosCliente().Procesar(Pedido("webmaster", "clienteId", a)).Estado);

            var p = Pedido("webmaster", "clienteId", a);
            p.TienePatente = _ => true;
            Assert.AreEqual(403, new EndpointVehiculosCliente().Procesar(p).Estado);
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Vehiculo().ListarParaCotizar(int.Parse(a)));
        });

        [TestMethod]
        public void A02_LimitePorMinuto() => Ejecutar(() =>
        {
            var envios = new Dictionary<string, List<DateTime>>();
            var a = ClienteConVehiculos().ToString();
            var t0 = DateTime.Now;
            for (int i = 0; i < EndpointVehiculosCliente.Maximo; i++)
            {
                var p = Pedido("operador", envios, "clienteId", a);
                p.Ahora = t0.AddSeconds(i);
                Assert.AreEqual(200, new EndpointVehiculosCliente().Procesar(p).Estado, "pedido " + (i + 1));
            }
            var otro = Pedido("operador", envios, "clienteId", a);
            otro.Ahora = t0.AddSeconds(45);
            Assert.AreEqual(429, new EndpointVehiculosCliente().Procesar(otro).Estado);

            // Cada endpoint lleva su propia cuenta: el limite de vehiculos no frena al RENAPER.
            var renaper = Pedido("operador", envios, "dni", "44123457");
            renaper.Ahora = t0.AddSeconds(45);
            Assert.AreEqual(200, new EndpointRenaper().Procesar(renaper).Estado);
        });

        // Lo que manda el navegador no alcanza: cotizar con un vehiculo de otro
        // cliente lo rechaza la BO.
        [TestMethod]
        public void A02_CotizarConUnVehiculoDeOtroCliente_LoRechazaLaBO() => Ejecutar(() =>
        {
            var a = ClienteConVehiculos();
            var b = ClienteConVehiculos(a);
            var deB = (int)Sql("SELECT TOP 1 Id FROM Vehiculo WHERE Activo = 1 AND ClienteId = " + b);
            OperarComo("operador");
            var producto = new BO_Producto().Listar().First();
            var cobertura = new BO_TipoCobertura().Listar().First();
            var ex = Assert.ThrowsException<ExcepcionNegocio>(() =>
                new BO_Cotizacion().Cotizar(a, new List<int> { deB }, producto.Id, cobertura.Id, 12, new List<int>()));
            var patente = new BO_Vehiculo().ObtenerPorId(deB).Patente;
            Assert.AreEqual(Fabrica("ERR_COTIZACION_VEHICULO_AJENO", patente), ex.Message);
        });

        // ---------------- Pruebas sin base ----------------

        [TestMethod]
        public void Ajax_LimiteFrecuencia_VentanaDeUnMinuto()
        {
            var enviados = new List<DateTime>();
            var t0 = new DateTime(2026, 12, 22, 10, 0, 0);
            for (int i = 0; i < 3; i++) Assert.IsTrue(LimiteFrecuencia.Permitir(enviados, t0.AddSeconds(i), 3));
            Assert.IsFalse(LimiteFrecuencia.Permitir(enviados, t0.AddSeconds(59), 3));
            Assert.IsTrue(LimiteFrecuencia.Permitir(enviados, t0.AddSeconds(60.5), 3));
        }

        [TestMethod]
        public void Ajax_DelPropioSitio()
        {
            var ok = new PedidoAjax { Metodo = "POST", EsXhr = true };
            Assert.IsTrue(EndpointAjax.DelPropioSitio(ok), "navegador viejo, sin Sec-Fetch-Site");
            ok.SitioFetch = "same-origin";
            Assert.IsTrue(EndpointAjax.DelPropioSitio(ok));
            foreach (var sitio in new[] { "cross-site", "same-site", "none" })
                Assert.IsFalse(EndpointAjax.DelPropioSitio(new PedidoAjax { Metodo = "POST", EsXhr = true, SitioFetch = sitio }), sitio);
            Assert.IsFalse(EndpointAjax.DelPropioSitio(new PedidoAjax { Metodo = "PUT", EsXhr = true }));
        }
    }
}
