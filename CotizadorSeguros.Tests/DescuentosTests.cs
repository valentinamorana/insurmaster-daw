using System;
using System.Collections.Generic;
using CotizadorSeguros.BO.Descuentos;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Strategy (ICalculadorDescuento) + Factory (FactoryCalculadorDescuento).
    // Solo se prueban reglas que no consultan polizas en la base.
    [TestClass]
    public class DescuentosTests
    {
        private static Descuento Nuevo(TipoDescuento tipo, decimal valor, string codigo = "PROMO_OTONO",
                                       decimal? extra = null, decimal? montoMinimo = null) =>
            new Descuento
            {
                Codigo = codigo,
                Nombre = codigo,
                Tipo = tipo,
                Valor = valor,
                ValorExtra = extra,
                MontoMinimo = montoMinimo,
                Activo = true
            };

        private static List<Vehiculo> Vehiculos(params int[] aniosFabricacion)
        {
            var lista = new List<Vehiculo>();
            foreach (var anio in aniosFabricacion) lista.Add(new Vehiculo { AnioFabricacion = anio });
            return lista;
        }

        // ---- Factory ----

        [TestMethod]
        public void Factory_CreaElCalculadorSegunElTipo()
        {
            Assert.IsInstanceOfType(FactoryCalculadorDescuento.Crear(Nuevo(TipoDescuento.Porcentaje, 10)), typeof(DescuentoPorcentaje));
            Assert.IsInstanceOfType(FactoryCalculadorDescuento.Crear(Nuevo(TipoDescuento.MontoFijo, 10)), typeof(DescuentoMontoFijo));
            Assert.IsInstanceOfType(FactoryCalculadorDescuento.Crear(Nuevo(TipoDescuento.Escalonado, 10)), typeof(DescuentoEscalonado));
        }

        [TestMethod]
        public void Factory_TipoDesconocido_Lanza()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                FactoryCalculadorDescuento.Crear(Nuevo((TipoDescuento)999, 10)));
        }

        // ---- Calculo ----

        [TestMethod]
        public void Porcentaje_CalculaYRedondeaADosDecimales()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 10));

            Assert.AreEqual(1234.57m, calc.Calcular(12345.67m));
        }

        [TestMethod]
        public void Porcentaje_FueraDeRango_SeAcotaEntre0y100()
        {
            Assert.AreEqual(1000m, new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 150)).Calcular(1000m));
            Assert.AreEqual(0m, new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, -20)).Calcular(1000m));
        }

        [TestMethod]
        public void MontoFijo_NoSuperaLaPrima()
        {
            var calc = new DescuentoMontoFijo(Nuevo(TipoDescuento.MontoFijo, 5000));

            Assert.AreEqual(5000m, calc.Calcular(20000m));
            Assert.AreEqual(3000m, calc.Calcular(3000m));
        }

        [TestMethod]
        public void Escalonado_BaseSobreTodoMasExtraSobreElExcedente()
        {
            // 8% base + 4% adicional sobre lo que supera $100.000
            var calc = new DescuentoEscalonado(Nuevo(TipoDescuento.Escalonado, 8, "ESCALONADO_PREMIUM", 4, 100000));

            Assert.AreEqual(4000m, calc.Calcular(50000m), "Debajo del umbral: solo la base");
            Assert.AreEqual(14000m, calc.Calcular(150000m), "150.000*8% + 50.000*4%");
            Assert.AreEqual(0m, calc.Calcular(0m));
        }

        [TestMethod]
        public void Escalonado_UnaPrimaMayorNuncaPagaMenos()
        {
            var calc = new DescuentoEscalonado(Nuevo(TipoDescuento.Escalonado, 8, "ESCALONADO_PREMIUM", 4, 100000));

            var netoDebajo = 99999m - calc.Calcular(99999m);
            var netoArriba = 100001m - calc.Calcular(100001m);

            Assert.IsTrue(netoArriba > netoDebajo, $"{netoArriba} deberia ser mayor que {netoDebajo}");
        }

        // ---- Aplicabilidad ----

        [TestMethod]
        public void EsAplicable_DescuentoInactivo_NoAplica()
        {
            var d = Nuevo(TipoDescuento.Porcentaje, 10);
            d.Activo = false;

            Assert.IsFalse(new DescuentoPorcentaje(d).EsAplicable(1000m, null, Vehiculos()));
        }

        [TestMethod]
        public void EsAplicable_FueraDeVigencia_NoAplica()
        {
            var vencido = Nuevo(TipoDescuento.Porcentaje, 10);
            vencido.FechaFinVigencia = DateTime.Today.AddDays(-1);
            var futuro = Nuevo(TipoDescuento.Porcentaje, 10);
            futuro.FechaInicioVigencia = DateTime.Today.AddDays(1);

            Assert.IsFalse(new DescuentoPorcentaje(vencido).EsAplicable(1000m, null, Vehiculos()));
            Assert.IsFalse(new DescuentoPorcentaje(futuro).EsAplicable(1000m, null, Vehiculos()));
        }

        [TestMethod]
        public void EsAplicable_CodigoSinRegla_NoAplica()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 10, "CODIGO_INVENTADO"));

            Assert.IsFalse(calc.EsAplicable(1000m, new Cliente(), Vehiculos(2024)));
        }

        [TestMethod]
        public void MultiplesVehiculos_AplicaDesdeDos()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 15, "MULTIPLE_VEH"));
            var anio = DateTime.Today.Year;

            Assert.IsFalse(calc.EsAplicable(1000m, null, Vehiculos(anio)));
            Assert.IsTrue(calc.EsAplicable(1000m, null, Vehiculos(anio, anio)));
        }

        [TestMethod]
        public void VehiculoNuevo_TodosHastaTresAnios()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 5, "VEHICULO_NUEVO"));
            var anio = DateTime.Today.Year;

            Assert.IsTrue(calc.EsAplicable(1000m, null, Vehiculos(anio - 1, anio + 1)));
            Assert.IsFalse(calc.EsAplicable(1000m, null, Vehiculos(anio - 1, anio - 10)));
            Assert.IsFalse(calc.EsAplicable(1000m, null, Vehiculos()), "Sin vehiculos no aplica");
        }

        [TestMethod]
        public void BuenConductor_MayorDe25SinAntecedentesNiSiniestros()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 10, "BUEN_CONDUCTOR"));
            var bueno = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-30) };
            var joven = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-20) };
            var conSiniestro = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-30), CantidadSiniestros = 1 };
            var conAntecedentes = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-30), AntecedentesNegativos = true };

            Assert.IsTrue(calc.EsAplicable(1000m, bueno, Vehiculos()));
            Assert.IsFalse(calc.EsAplicable(1000m, joven, Vehiculos()));
            Assert.IsFalse(calc.EsAplicable(1000m, conSiniestro, Vehiculos()));
            Assert.IsFalse(calc.EsAplicable(1000m, conAntecedentes, Vehiculos()));
            Assert.IsFalse(calc.EsAplicable(1000m, null, Vehiculos()));
        }

        [TestMethod]
        public void PrimaAlta_UsaMontoMinimoComoUmbral()
        {
            var conUmbral = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 5, "PRIMA_ALTA", montoMinimo: 100000));
            var sinUmbral = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 5, "PRIMA_ALTA"));

            Assert.IsTrue(conUmbral.EsAplicable(150000m, null, Vehiculos()));
            Assert.IsFalse(conUmbral.EsAplicable(50000m, null, Vehiculos()));
            Assert.IsFalse(sinUmbral.EsAplicable(150000m, null, Vehiculos()));
        }

        [TestMethod]
        public void PagoAnual_NoAplicaAlCotizar()
        {
            var calc = new DescuentoPorcentaje(Nuevo(TipoDescuento.Porcentaje, 10, "PAGO_ANUAL"));

            Assert.IsFalse(calc.EsAplicable(1000m, new Cliente(), Vehiculos()));
        }

        [TestMethod]
        public void MontoFijo_MayorQueLaPrima_NoAplica()
        {
            var calc = new DescuentoMontoFijo(Nuevo(TipoDescuento.MontoFijo, 5000, "PROMO_OTONO"));

            Assert.IsFalse(calc.EsAplicable(3000m, null, Vehiculos()));
            Assert.IsTrue(calc.EsAplicable(8000m, null, Vehiculos()));
        }

        // ---- Entidades ----

        [TestMethod]
        public void Vehiculo_ModeloDelAnioSiguiente_TieneAntiguedadCero()
        {
            var v = new Vehiculo { AnioFabricacion = DateTime.Today.Year + 1 };

            Assert.AreEqual(0, v.AntiguedadAnios);
        }

        [TestMethod]
        public void Cliente_Edad_RestaUnAnioSiNoCumplioTodavia()
        {
            var cumpleManiana = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-30).AddDays(1) };
            var cumpleHoy = new Cliente { FechaNacimiento = DateTime.Today.AddYears(-30) };

            Assert.AreEqual(29, cumpleManiana.Edad);
            Assert.AreEqual(30, cumpleHoy.Edad);
        }
    }
}
