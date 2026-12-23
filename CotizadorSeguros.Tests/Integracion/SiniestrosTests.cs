using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CotizadorSeguros.BO;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CotizadorSeguros.Tests.Integracion.BaseDePrueba;

namespace CotizadorSeguros.Tests.Integracion
{
    // M-01: denuncia, resolucion y cantidad de siniestros calculada.
    [TestClass]
    public class SiniestrosTests
    {
        private const string DniMaria = "37843948";

        private static string Diferencias() =>
            string.Join("; ", VerificadorIntegridad.Verificar().Select(d => d.Tabla + " " + d.Fila + " " + d.Clase));

        private static Cliente Maria() => new BO_Cliente().ObtenerPorDni(DniMaria);

        // Poliza vigente de Maria (id, vehiculo).
        private static Poliza PolizaDeMaria()
        {
            var id = new BO_Poliza().ListarSinRelaciones().First(p => p.ClienteId == Maria().Id).Id;
            return new BO_Poliza().ObtenerPorId(id);
        }

        private static Siniestro Denunciar(Poliza p, TipoSiniestro tipo = TipoSiniestro.Choque) =>
            new BO_Siniestro().Denunciar(p.Id, p.Vehiculos[0].VehiculoId, DateTime.Today, tipo, "Choque en la esquina.", 300000m);

        private static decimal PrimaDeCotizar(Poliza p) =>
            new BO_Cotizacion().Cotizar(p.ClienteId, new List<int> { p.Vehiculos[0].VehiculoId }, p.ProductoId, p.TipoCoberturaId, 12).PrimaFinal;

        // Un vehiculo con poliza vigente no se cotiza: se le quita la poliza (cancelada).
        private static void LiberarVehiculo(Poliza p)
        {
            OperarComo("supervisor");
            new BO_Poliza().Cancelar(p.Id, "Pedido del cliente");
        }

        private static void Rechaza(string clave, Action accion)
        {
            var ex = Assert.ThrowsException<ExcepcionNegocio>(accion, clave);
            var esperado = TraduccionesSemilla.TextoDeFabrica(clave, "es").Split('{')[0];
            StringAssert.StartsWith(ex.Message, esperado);
        }

        // ---- Denuncia ----

        [TestMethod]
        public void M01_NoSeDenunciaSobreUnaPolizaNoVigente() => Ejecutar(() =>
        {
            OperarComo("operador");
            var p = PolizaDeMaria();
            var bo = new BO_Siniestro();
            var vehiculo = p.Vehiculos[0].VehiculoId;
            var antes = Contar("Siniestro");

            Rechaza("ERR_SINIESTRO_POLIZA_NO_VIGENTE", () => bo.Denunciar(p.Id, vehiculo, p.FechaInicio.AddDays(-1), TipoSiniestro.Robo, "Robo", 100m));
            Rechaza("ERR_SINIESTRO_FECHA_FUTURA", () => bo.Denunciar(p.Id, vehiculo, DateTime.Today.AddDays(1), TipoSiniestro.Robo, "Robo", 100m));
            LiberarVehiculo(p);
            Rechaza("ERR_SINIESTRO_POLIZA_NO_VIGENTE", () => bo.Denunciar(p.Id, vehiculo, DateTime.Today, TipoSiniestro.Robo, "Robo", 100m));
            Assert.AreEqual(antes, Contar("Siniestro"));
        });

        [TestMethod]
        public void M01_LaDenunciaValidaVehiculoMontoTextoYDuplicados() => Ejecutar(() =>
        {
            OperarComo("operador");
            var p = PolizaDeMaria();
            var bo = new BO_Siniestro();
            var vehiculo = p.Vehiculos[0].VehiculoId;
            var ajeno = (int)Sql($"SELECT TOP 1 Id FROM Vehiculo WHERE ClienteId <> {p.ClienteId}");

            Rechaza("ERR_SINIESTRO_VEHICULO_AJENO", () => bo.Denunciar(p.Id, ajeno, DateTime.Today, TipoSiniestro.Robo, "Robo", 100m));
            Rechaza("ERR_SINIESTRO_MONTO", () => bo.Denunciar(p.Id, vehiculo, DateTime.Today, TipoSiniestro.Robo, "Robo", 0m));
            Rechaza("ERR_SINIESTRO_DESCRIPCION", () => bo.Denunciar(p.Id, vehiculo, DateTime.Today, TipoSiniestro.Robo, "  ", 100m));

            var s = Denunciar(p);
            StringAssert.StartsWith(s.Numero, "SIN-" + DateTime.Today.ToString("yyyyMMdd") + "-");
            Rechaza("ERR_SINIESTRO_DUPLICADO", () => Denunciar(p));
            Assert.AreEqual("", Diferencias());
        });

        // La vigencia sale del historial de versiones y no del estado de hoy.
        [TestMethod]
        public void M01_VigenciaEnUnaFecha_SaleDeLasVersiones()
        {
            PolizaVersion V(int n, string desde, EstadoPoliza estado) => new PolizaVersion
            {
                NumeroRevision = n, FechaVigencia = DateTime.Parse(desde), Estado = estado,
                FechaInicio = new DateTime(2026, 1, 1), FechaFin = new DateTime(2026, 12, 31), SnapshotVehiculos = "AAA111:10"
            };
            var versiones = new[]
            {
                V(1, "2026-01-01", EstadoPoliza.Vigente), V(2, "2026-03-10", EstadoPoliza.Suspendida),
                V(3, "2026-04-10", EstadoPoliza.Vigente), V(4, "2026-06-01", EstadoPoliza.Cancelada)
            };
            Assert.AreEqual(1, BO_Siniestro.VersionVigente(versiones, new DateTime(2026, 2, 1))?.NumeroRevision);
            Assert.IsNull(BO_Siniestro.VersionVigente(versiones, new DateTime(2026, 3, 20)), "Suspendida");
            Assert.AreEqual(3, BO_Siniestro.VersionVigente(versiones, new DateTime(2026, 5, 1))?.NumeroRevision);
            Assert.IsNull(BO_Siniestro.VersionVigente(versiones, new DateTime(2026, 6, 1)), "Cancelada");
            Assert.IsNull(BO_Siniestro.VersionVigente(versiones, new DateTime(2025, 12, 31)), "Antes de empezar");

            var otro = new PolizaVehiculo { Vehiculo = new Vehiculo { Patente = "BBB222" }, FechaBaja = new DateTime(2026, 2, 1) };
            Assert.IsFalse(BO_Siniestro.CubiertoEn(versiones[2], versiones, otro, new DateTime(2026, 5, 1)));
        }

        // ---- Permisos ----

        [TestMethod]
        public void M01_ElOperadorDenunciaPeroNoResuelve_YElWebmasterNoVe() => Ejecutar(() =>
        {
            OperarComo("operador");
            var s = Denunciar(PolizaDeMaria());
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Siniestro().CambiarEstado(s.Id, EstadoSiniestro.EnEvaluacion, "Lo miro"));
            Assert.AreEqual("Denunciado", (string)Sql($"SELECT Estado FROM Siniestro WHERE Id = {s.Id}"));
            OperarComo("webmaster");
            Assert.ThrowsException<ExcepcionNegocio>(() => new BO_Siniestro().Listar(null));
        });

        // ---- Resolucion y factor de antecedentes ----

        [TestMethod]
        public void M01_UnAprobadoSubeLaProximaCotizacion_YUnRechazadoNo() => Ejecutar(() =>
        {
            var bo = new BO_Siniestro();
            OperarComo("operador");
            var p = PolizaDeMaria();
            var aprobado = Denunciar(p);
            var rechazado = Denunciar(p, TipoSiniestro.Cristales);
            LiberarVehiculo(p);
            Assert.AreEqual(1, Maria().CantidadSiniestros, "Solo el historico de la semilla");
            var primaAntes = PrimaDeCotizar(p);

            bo.CambiarEstado(rechazado.Id, EstadoSiniestro.EnEvaluacion, "Peritaje");
            bo.CambiarEstado(rechazado.Id, EstadoSiniestro.Rechazado, "No corresponde");
            Assert.AreEqual(1, Maria().CantidadSiniestros);
            Assert.AreEqual(primaAntes, PrimaDeCotizar(p), "Un rechazado no cambia el precio");

            bo.CambiarEstado(aprobado.Id, EstadoSiniestro.EnEvaluacion, "Peritaje");
            Assert.AreEqual(primaAntes, PrimaDeCotizar(p), "En evaluacion tampoco");
            bo.CambiarEstado(aprobado.Id, EstadoSiniestro.Aprobado, "Corresponde", 250000m);
            Assert.AreEqual(2, Maria().CantidadSiniestros);
            var primaDespues = PrimaDeCotizar(p);
            Assert.IsTrue(primaDespues > primaAntes, $"{primaDespues} tendria que ser mayor que {primaAntes}");

            bo.CambiarEstado(aprobado.Id, EstadoSiniestro.Pagado, "Transferencia");
            Assert.AreEqual(2, Maria().CantidadSiniestros, "Pagado cuenta una sola vez");
            Assert.AreEqual(primaDespues, PrimaDeCotizar(p));

            Assert.AreEqual(250000m, (decimal)Sql($"SELECT MontoAprobado FROM Siniestro WHERE Id = {aprobado.Id}"));
            bo.ObtenerDetalle(aprobado.Id, out var historial);
            CollectionAssert.AreEqual(new[] { "Denunciado", "EnEvaluacion", "Aprobado", "Pagado" }, historial.Select(h => h.EstadoNuevo.ToString()).ToArray());
            Assert.AreEqual("Transferencia", historial.Last().Comentario);
            Assert.AreEqual("supervisor", historial.Last().NombreUsuario);
            Assert.AreEqual("", Diferencias());
        });

        [TestMethod]
        public void M01_TransicionesInvalidasYComentarioObligatorio() => Ejecutar(() =>
        {
            var bo = new BO_Siniestro();
            OperarComo("supervisor");
            var s = Denunciar(PolizaDeMaria());
            Rechaza("ERR_SINIESTRO_TRANSICION", () => bo.CambiarEstado(s.Id, EstadoSiniestro.Aprobado, "Directo", 10m));
            Rechaza("ERR_SINIESTRO_COMENTARIO", () => bo.CambiarEstado(s.Id, EstadoSiniestro.EnEvaluacion, " "));
            bo.CambiarEstado(s.Id, EstadoSiniestro.EnEvaluacion, "Peritaje");
            Rechaza("ERR_SINIESTRO_MONTO_APROBADO", () => bo.CambiarEstado(s.Id, EstadoSiniestro.Aprobado, "Ok"));
            Rechaza("ERR_SINIESTRO_MONTO", () => bo.CambiarEstado(s.Id, EstadoSiniestro.Aprobado, "Ok", 0m));
            // Un historico ya esta resuelto: no se paga.
            var historico = (int)Sql("SELECT TOP 1 Id FROM Siniestro WHERE EsHistorico = 1");
            Rechaza("ERR_SINIESTRO_TRANSICION", () => bo.CambiarEstado(historico, EstadoSiniestro.Pagado, "Pago"));
        });

        [TestMethod]
        public void M01_SoloCuentanLosUltimosAnios_YLaVistaDiceLoMismo() => Ejecutar(() =>
        {
            const string vista = "SELECT CantidadSiniestros FROM VW_ClienteCompleto WHERE Dni = '" + DniMaria + "'";
            var maria = Maria().Id;
            new DAL_Siniestro().Alta(new Siniestro
            {
                ClienteId = maria, FechaOcurrencia = DateTime.Today.AddYears(-6), FechaDenuncia = DateTime.Today,
                Tipo = TipoSiniestro.Otro, Descripcion = "Viejo", Estado = EstadoSiniestro.Aprobado, EsHistorico = true
            }, null, "Viejo");
            Assert.AreEqual(1, Maria().CantidadSiniestros);
            Assert.AreEqual(1, (int)Sql(vista));

            FijarConfiguracion("SINIESTROS_ANIOS", "7");
            Assert.AreEqual(2, Maria().CantidadSiniestros);
            Assert.AreEqual(2, new BO_Cliente().Listar().Single(c => c.Id == maria).CantidadSiniestros);
            Assert.AreEqual(2, (int)Sql(vista));
            Assert.AreEqual("", Diferencias());
        });

        // ---- El valor ya no se carga a mano ----

        [TestMethod]
        public void M01_LaCantidadDelCliente_NoSePuedeTocarPorPantallaNiPorXml() => Ejecutar(() =>
        {
            OperarComo("supervisor");
            var bo = new BO_Cliente();
            var c = Maria();
            c.CantidadSiniestros = 0;
            c.Telefono = "11-0000-0000";
            bo.Guardar(c, null, out _);
            Assert.AreEqual(1, Maria().CantidadSiniestros);
            Assert.AreEqual("11-0000-0000", Maria().Telefono);

            // Exporta el valor calculado; al importar se ignora y se avisa.
            var salida = new MemoryStream();
            bo.ExportarXml(salida);
            var xml = Encoding.UTF8.GetString(salida.ToArray());
            StringAssert.Contains(xml, "<CantidadSiniestros>1</CantidadSiniestros>");
            var uno = @"<Clientes><Cliente><Dni>30555111</Dni><Nombre>Ana</Nombre><Apellido>Lopez</Apellido><FechaNacimiento>1985-02-03</FechaNacimiento>
                <Email>ana@example.com</Email><Telefono/><Direccion/><CodigoPostal>CABA</CodigoPostal><CantidadSiniestros>3</CantidadSiniestros>
                <AntecedentesNegativos>false</AntecedentesNegativos><RequiereAprobacionEspecial>false</RequiereAprobacionEspecial><Validado>false</Validado></Cliente></Clientes>";
            Assert.AreEqual(1, bo.ImportarXml(new MemoryStream(Encoding.UTF8.GetBytes(uno)), null, out var avisos));
            Assert.AreEqual(1, avisos.Count);
            Assert.AreEqual(0, bo.ObtenerPorDni("30555111").CantidadSiniestros);
        });

        // ---- Integridad ----

        // Datos cifrados y el UPDATE de la demo: lo detecta el DVH, y ademas sube el factor.
        [TestMethod]
        public void M01_AprobarElRechazadoPorSql_SeDetecta() => Ejecutar(() =>
        {
            Assert.AreEqual(0, Contar("Siniestro WHERE CONVERT(NVARCHAR(MAX), Descripcion) LIKE N'%granizo%'"));
            Assert.AreEqual(1, Maria().CantidadSiniestros);
            Assert.AreEqual("", Diferencias());

            Sql(@"UPDATE s SET Estado = 'Aprobado' FROM Siniestro s JOIN Cliente c ON c.Id = s.ClienteId
                  WHERE c.DniHash = dbo.fn_HashDni(N'37843948') AND s.Estado = 'Rechazado';");

            Assert.AreEqual(2, Maria().CantidadSiniestros);
            StringAssert.Contains(Diferencias(), "Siniestro ");
            Assert.IsTrue(VerificadorIntegridad.Comprometido);
        });

        [TestMethod]
        public void M01_AsegurarElRechazadoDeLaDemo_NoLoRepite() => Ejecutar(() =>
        {
            var antes = Contar("Siniestro");
            DatosDemoHistoricos.AsegurarSiniestroRechazado();
            Assert.AreEqual(antes, Contar("Siniestro"));

            Sql("DELETE h FROM SiniestroHistorial h JOIN Siniestro s ON s.Id = h.SiniestroId WHERE s.EsHistorico = 0; DELETE Siniestro WHERE EsHistorico = 0");
            new DAL_DigitoVerificador().SellarTabla("Siniestro");
            new DAL_DigitoVerificador().SellarTabla("SiniestroHistorial");
            DatosDemoHistoricos.AsegurarSiniestroRechazado();
            Assert.AreEqual(1, Contar("Siniestro WHERE Estado = 'Rechazado'"));
            Assert.AreEqual("", Diferencias());
        });
    }
}
