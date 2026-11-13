using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CotizadorSeguros.Tests
{
    // Patron Composite de seguridad: Componente (raiz), Familia (compuesto) y
    // Patente (hoja). El usuario recibe permisos de cualquier mezcla de ambos.
    [TestClass]
    public class FamiliaPatenteTests
    {
        private int _proximoId = 1;

        private Patente NuevaPatente(string codigo) =>
            new Patente(codigo, "Patente " + codigo) { Id = _proximoId++ };

        private Familia NuevaFamilia(string nombre, params Componente[] hijos)
        {
            var familia = new Familia(nombre) { Id = _proximoId++ };
            foreach (var hijo in hijos) familia.AgregarHijo(hijo);
            return familia;
        }

        // ---- Patente (hoja) ----

        [TestMethod]
        public void Patente_OtorgaSuPropioCodigo()
        {
            var patente = NuevaPatente("ABM_CLIENTE");

            Assert.IsTrue(patente.TienePatente("ABM_CLIENTE"));
        }

        [TestMethod]
        public void Patente_NoDistingueMayusculas()
        {
            var patente = NuevaPatente("ABM_CLIENTE");

            Assert.IsTrue(patente.TienePatente("abm_cliente"));
        }

        [TestMethod]
        public void Patente_NoOtorgaOtroCodigo()
        {
            var patente = NuevaPatente("ABM_CLIENTE");

            Assert.IsFalse(patente.TienePatente("ABM_POLIZA"));
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void Patente_CodigoVacio_NoOtorgaNada(string codigo)
        {
            var patente = NuevaPatente("ABM_CLIENTE");

            Assert.IsFalse(patente.TienePatente(codigo));
        }

        [TestMethod]
        public void Patente_EsHoja()
        {
            var patente = NuevaPatente("ABM_CLIENTE");

            Assert.IsFalse(patente.EsFamilia);
            Assert.AreEqual(Componente.TipoPatente, patente.TipoComponente);
            Assert.IsFalse(patente.ContieneA(999));
        }

        // ---- Familia (compuesto) ----

        [TestMethod]
        public void Familia_OtorgaLasPatentesDeSusHijos()
        {
            var familia = NuevaFamilia("Ventas", NuevaPatente("COTIZAR"), NuevaPatente("EMITIR"));

            Assert.IsTrue(familia.TienePatente("COTIZAR"));
            Assert.IsTrue(familia.TienePatente("EMITIR"));
            Assert.IsFalse(familia.TienePatente("ABM_USUARIO"));
        }

        [TestMethod]
        public void Familia_NoTieneCodigoPropio()
        {
            var familia = NuevaFamilia("Ventas");

            Assert.IsNull(familia.Codigo);
            Assert.IsTrue(familia.EsFamilia);
            Assert.AreEqual(Componente.TipoFamilia, familia.TipoComponente);
        }

        [TestMethod]
        public void Familia_Vacia_NoOtorgaNada()
        {
            var familia = NuevaFamilia("Vacia");

            Assert.IsFalse(familia.TienePatente("COTIZAR"));
            Assert.AreEqual(0, familia.PatentesEfectivas().Count);
        }

        [TestMethod]
        public void Familia_Anidada_OtorgaPatentesDeTodosLosNiveles()
        {
            // Administrador > Supervisor > Vendedor > COTIZAR
            var vendedor = NuevaFamilia("Vendedor", NuevaPatente("COTIZAR"));
            var supervisor = NuevaFamilia("Supervisor", vendedor, NuevaPatente("APROBAR_DESCUENTO"));
            var administrador = NuevaFamilia("Administrador", supervisor, NuevaPatente("ABM_USUARIO"));

            Assert.IsTrue(administrador.TienePatente("COTIZAR"));
            Assert.IsTrue(administrador.TienePatente("APROBAR_DESCUENTO"));
            Assert.IsTrue(administrador.TienePatente("ABM_USUARIO"));
            Assert.IsFalse(vendedor.TienePatente("ABM_USUARIO"), "Un hijo no hereda permisos del padre.");
        }

        [TestMethod]
        public void Familia_PatentesEfectivas_SinRepetidosYOrdenadas()
        {
            var cotizar = NuevaPatente("COTIZAR");
            var vendedor = NuevaFamilia("Vendedor", cotizar, NuevaPatente("EMITIR"));
            // COTIZAR llega dos veces: directa y a traves de Vendedor.
            var supervisor = NuevaFamilia("Supervisor", vendedor, cotizar, NuevaPatente("APROBAR"));

            var codigos = supervisor.PatentesEfectivas().Select(p => p.Codigo).ToList();

            CollectionAssert.AreEqual(new[] { "APROBAR", "COTIZAR", "EMITIR" }, codigos);
            Assert.AreEqual(3, supervisor.CantidadPatentes);
        }

        [TestMethod]
        public void Familia_AgregarHijo_IgnoraDuplicadosYNulos()
        {
            var cotizar = NuevaPatente("COTIZAR");
            var familia = NuevaFamilia("Ventas");

            familia.AgregarHijo(cotizar);
            familia.AgregarHijo(cotizar);
            familia.AgregarHijo(null);

            Assert.AreEqual(1, familia.CantidadComponentes);
        }

        [TestMethod]
        public void Familia_ContieneA_DirectoYTransitivo()
        {
            var cotizar = NuevaPatente("COTIZAR");
            var vendedor = NuevaFamilia("Vendedor", cotizar);
            var supervisor = NuevaFamilia("Supervisor", vendedor);

            Assert.IsTrue(supervisor.ContieneA(vendedor.Id), "Hijo directo");
            Assert.IsTrue(supervisor.ContieneA(cotizar.Id), "Nieto");
            Assert.IsFalse(vendedor.ContieneA(supervisor.Id), "El padre no es hijo del hijo");
            Assert.IsFalse(supervisor.ContieneA(9999));
        }

        // ---- Ciclos (FamiliaHijo modificada por fuera de la aplicacion) ----

        [TestMethod]
        public void Familia_ConCiclo_NoSeCuelga()
        {
            var a = NuevaFamilia("A");
            var b = NuevaFamilia("B", NuevaPatente("COTIZAR"));
            a.AgregarHijo(b);
            b.AgregarHijo(a); // ciclo A -> B -> A

            Assert.IsTrue(a.TienePatente("COTIZAR"));
            Assert.IsFalse(a.TienePatente("NO_EXISTE"));
            Assert.AreEqual(1, a.PatentesEfectivas().Count);
            Assert.IsFalse(a.ContieneA(9999));
        }

        [TestMethod]
        public void Familia_QueSeContieneASiMisma_NoSeCuelga()
        {
            var a = NuevaFamilia("A", NuevaPatente("COTIZAR"));
            a.Hijos.Add(a);

            Assert.IsTrue(a.TienePatente("COTIZAR"));
            Assert.IsFalse(a.TienePatente("NO_EXISTE"));
        }

        // ---- Usuario ----

        [TestMethod]
        public void Usuario_ConFamiliaYPatenteSuelta_TieneAmbosPermisos()
        {
            var usuario = new Usuario
            {
                NombreUsuario = "vendedor1",
                Componentes = new List<Componente>
                {
                    NuevaFamilia("Vendedor", NuevaPatente("COTIZAR"), NuevaPatente("EMITIR")),
                    NuevaPatente("VER_BITACORA")
                }
            };

            Assert.IsTrue(usuario.TienePatente("COTIZAR"));
            Assert.IsTrue(usuario.TienePatente("VER_BITACORA"));
            Assert.IsFalse(usuario.TienePatente("ABM_USUARIO"));
        }

        [TestMethod]
        public void Usuario_SinComponentes_NoTienePermisos()
        {
            var usuario = new Usuario { NombreUsuario = "nuevo" };

            Assert.IsFalse(usuario.TienePatente("COTIZAR"));
            Assert.AreEqual(0, usuario.PatentesEfectivas().Count);
        }

        [TestMethod]
        public void Usuario_ComponentesNull_NoFalla()
        {
            var usuario = new Usuario { NombreUsuario = "roto", Componentes = null };

            Assert.IsFalse(usuario.TienePatente("COTIZAR"));
            Assert.AreEqual(0, usuario.PatentesEfectivas().Count);
        }

        [TestMethod]
        public void Usuario_PatentesEfectivas_UneFamiliasSinRepetir()
        {
            var cotizar = NuevaPatente("COTIZAR");
            var usuario = new Usuario
            {
                Componentes = new List<Componente>
                {
                    NuevaFamilia("Vendedor", cotizar, NuevaPatente("EMITIR")),
                    NuevaFamilia("Cotizador", cotizar),
                    cotizar
                }
            };

            var codigos = usuario.PatentesEfectivas().Select(p => p.Codigo).ToList();

            CollectionAssert.AreEqual(new[] { "COTIZAR", "EMITIR" }, codigos);
        }

        [TestMethod]
        public void Usuario_PierdePermisoAlQuitarloDeLaFamilia()
        {
            var emitir = NuevaPatente("EMITIR");
            var vendedor = NuevaFamilia("Vendedor", NuevaPatente("COTIZAR"), emitir);
            var usuario = new Usuario { Componentes = new List<Componente> { vendedor } };
            Assert.IsTrue(usuario.TienePatente("EMITIR"));

            vendedor.Hijos.Remove(emitir);

            Assert.IsFalse(usuario.TienePatente("EMITIR"));
            Assert.IsTrue(usuario.TienePatente("COTIZAR"));
        }
    }
}
