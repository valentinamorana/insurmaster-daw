using System;
using System.Collections.Generic;
using System.Linq;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    public static class SeedData
    {
        public static void Inicializar()
        {
            SeedAuth();
            SeedCatalogo();
        }

        // -------- Auth: permisos + familias + admin --------
        private static void SeedAuth()
        {
            var dalUsuario = new DAL_Usuario();
            if (dalUsuario.Listar(incluirInactivos: true).Any()) return;

            var dalPermiso = new DAL_Permiso();
            var bcrypt = typeof(BCrypt.Net.BCrypt);  // ensure assembly resolves

            var permisos = new[]
            {
                new Permiso("ABM_CLIENTE",     "Administracion de Clientes"),
                new Permiso("ABM_VEHICULO",    "Administracion de Vehiculos"),
                new Permiso("COTIZAR",         "Realizar Cotizaciones"),
                new Permiso("EMITIR_POLIZA",   "Emitir Polizas"),
                new Permiso("ENDOSAR_POLIZA",  "Realizar Endosos"),
                new Permiso("ABM_COBERTURA",   "Administracion de Tipos de Cobertura"),
                new Permiso("ABM_FACTOR",      "Administracion de Factores de Riesgo"),
                new Permiso("ABM_PRODUCTO",    "Administracion de Productos"),
                new Permiso("ABM_DESCUENTO",   "Administracion de Descuentos"),
                new Permiso("ABM_USUARIO",     "Administracion de Usuarios"),
                new Permiso("VER_BITACORA",    "Ver Bitacora del sistema")
            };
            foreach (var p in permisos)
            {
                Auditoria.AsignarCreacion(p);
                dalPermiso.AltaPermiso(p);
            }

            var operador = new Familia("Operador");
            Auditoria.AsignarCreacion(operador);
            dalPermiso.AltaFamilia(operador);
            foreach (var p in permisos.Where(x =>
                x.Codigo == "ABM_CLIENTE" || x.Codigo == "ABM_VEHICULO" ||
                x.Codigo == "COTIZAR"     || x.Codigo == "EMITIR_POLIZA"))
            {
                dalPermiso.AgregarHijoAFamilia(operador.Id, p.Id);
            }

            var supervisor = new Familia("Supervisor");
            Auditoria.AsignarCreacion(supervisor);
            dalPermiso.AltaFamilia(supervisor);
            foreach (var p in permisos.Where(x =>
                x.Codigo == "ABM_CLIENTE" || x.Codigo == "ABM_VEHICULO" ||
                x.Codigo == "COTIZAR"     || x.Codigo == "EMITIR_POLIZA" ||
                x.Codigo == "ENDOSAR_POLIZA"))
            {
                dalPermiso.AgregarHijoAFamilia(supervisor.Id, p.Id);
            }

            var admin = new Familia("Administrador");
            Auditoria.AsignarCreacion(admin);
            dalPermiso.AltaFamilia(admin);
            foreach (var p in permisos)
            {
                dalPermiso.AgregarHijoAFamilia(admin.Id, p.Id);
            }

            var usuario = new Usuario
            {
                NombreUsuario = "admin",
                Email = "admin@cotizador.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("demoadmin-26"),
                Bloqueado = false,
                IntentosFallidos = 0
            };
            Auditoria.AsignarCreacion(usuario);
            dalUsuario.Alta(usuario);
            dalUsuario.AsignarComponente(usuario.Id, admin.Id);
        }

        // -------- Catalogo: productos, coberturas, factores, descuentos --------
        private static void SeedCatalogo()
        {
            SeedProductos();
            SeedCoberturas();
            SeedFactoresRiesgo();
            SeedDescuentos();
        }

        private static void SeedProductos()
        {
            var dal = new DAL_Producto();
            if (dal.Listar().Any()) return;

            var productos = new[]
            {
                new Producto
                {
                    Nombre = "Auto Particular Standard",
                    TipoSeguro = "AUTO_PARTICULAR",
                    PrimaBase = 50000m,
                    EdadMinima = 18, EdadMaxima = 75, AnioMinimoVehiculo = 1990,
                    Descripcion = "Cobertura para vehiculos de uso particular."
                },
                new Producto
                {
                    Nombre = "Auto Comercial Flota",
                    TipoSeguro = "AUTO_COMERCIAL",
                    PrimaBase = 80000m,
                    EdadMinima = 21, EdadMaxima = 70, AnioMinimoVehiculo = 2000,
                    Descripcion = "Para vehiculos de uso comercial o flotas corporativas."
                },
                new Producto
                {
                    Nombre = "Moto Standard",
                    TipoSeguro = "MOTO",
                    PrimaBase = 30000m,
                    EdadMinima = 18, EdadMaxima = 65, AnioMinimoVehiculo = 2000,
                    Descripcion = "Cobertura para motocicletas particulares."
                }
            };

            foreach (var p in productos)
            {
                Auditoria.AsignarCreacion(p);
                dal.Alta(p);
            }
        }

        private static void SeedCoberturas()
        {
            var dal = new DAL_TipoCobertura();
            if (dal.Listar().Any()) return;

            var coberturas = new[]
            {
                new TipoCobertura
                {
                    Nombre = "RC Basica",
                    Tipo = CategoriaCobertura.ResponsabilidadCivil,
                    PorcentajePrima = 0m,
                    Franquicia = 0m,
                    SumaAsegurada = 5000000m,
                    PrimaBase = 30000m,
                    Descripcion = "Responsabilidad civil obligatoria a terceros."
                },
                new TipoCobertura
                {
                    Nombre = "Terceros Completos Plata",
                    Tipo = CategoriaCobertura.TercerosCompletos,
                    PorcentajePrima = 15m,
                    Franquicia = 50000m,
                    LimiteCobertura = 10000000m,
                    SumaAsegurada = 10000000m,
                    PrimaBase = 40000m,
                    Descripcion = "Terceros + robo e incendio total."
                },
                new TipoCobertura
                {
                    Nombre = "Terceros Completos Oro",
                    Tipo = CategoriaCobertura.TercerosCompletos,
                    PorcentajePrima = 25m,
                    Franquicia = 30000m,
                    LimiteCobertura = 15000000m,
                    SumaAsegurada = 15000000m,
                    PrimaBase = 55000m,
                    Descripcion = "Terceros + robo total, parcial e incendio."
                },
                new TipoCobertura
                {
                    Nombre = "Todo Riesgo Plata",
                    Tipo = CategoriaCobertura.TodoRiesgo,
                    PorcentajePrima = 50m,
                    Franquicia = 80000m,
                    LimiteCobertura = 20000000m,
                    SumaAsegurada = 20000000m,
                    PrimaBase = 80000m,
                    Descripcion = "Todo riesgo con franquicia."
                },
                new TipoCobertura
                {
                    Nombre = "Todo Riesgo Premium",
                    Tipo = CategoriaCobertura.TodoRiesgo,
                    PorcentajePrima = 80m,
                    Franquicia = 40000m,
                    LimiteCobertura = 30000000m,
                    SumaAsegurada = 30000000m,
                    PrimaBase = 120000m,
                    Descripcion = "Todo riesgo full sin restricciones."
                }
            };

            foreach (var c in coberturas)
            {
                Auditoria.AsignarCreacion(c);
                dal.Alta(c);
            }
        }

        private static void SeedFactoresRiesgo()
        {
            var dal = new DAL_FactorRiesgo();
            if (dal.Listar().Any()) return;

            var factores = new List<FactorRiesgo>
            {
                // Edad (rangos)
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "18-25", Multiplicador = 1.40m, Descripcion = "Conductor joven" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "26-35", Multiplicador = 1.10m, Descripcion = "Adulto joven" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "36-50", Multiplicador = 1.00m, Descripcion = "Adulto" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "51-65", Multiplicador = 1.05m, Descripcion = "Adulto mayor" },
                new FactorRiesgo { Tipo = TipoFactor.Edad, Clave = "66+",   Multiplicador = 1.25m, Descripcion = "Tercera edad" },

                // Zona (codigo postal categorizado)
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "CABA",     Multiplicador = 1.30m, Descripcion = "Capital Federal" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "GBA",      Multiplicador = 1.15m, Descripcion = "Gran Buenos Aires" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "INTERIOR", Multiplicador = 1.00m, Descripcion = "Interior del pais" },
                new FactorRiesgo { Tipo = TipoFactor.Zona, Clave = "RURAL",    Multiplicador = 0.90m, Descripcion = "Zona rural" },

                // Antiguedad vehiculo (rangos en anios)
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "0-3",  Multiplicador = 1.20m, Descripcion = "Vehiculo nuevo (mayor valor)" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "4-7",  Multiplicador = 1.05m, Descripcion = "Vehiculo seminuevo" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "8-15", Multiplicador = 1.00m, Descripcion = "Vehiculo de uso" },
                new FactorRiesgo { Tipo = TipoFactor.AntiguedadVehiculo, Clave = "16+",  Multiplicador = 1.15m, Descripcion = "Vehiculo antiguo" },

                // Tipo vehiculo (debe coincidir con DdlTipo de Vehiculos.aspx)
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "SEDAN",     Multiplicador = 1.00m, Descripcion = "Sedan estandar" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "FAMILIAR",  Multiplicador = 0.95m, Descripcion = "Familiar / hatchback" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "SUV",       Multiplicador = 1.20m, Descripcion = "SUV" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "CAMIONETA", Multiplicador = 1.10m, Descripcion = "Pick-up / camioneta" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "COMERCIAL", Multiplicador = 1.30m, Descripcion = "Uso comercial" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "DEPORTIVO", Multiplicador = 1.50m, Descripcion = "Deportivo" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "COUPE",     Multiplicador = 1.30m, Descripcion = "Coupe" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "PREMIUM",   Multiplicador = 1.40m, Descripcion = "Premium" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "LUJO",      Multiplicador = 1.60m, Descripcion = "Lujo" },
                new FactorRiesgo { Tipo = TipoFactor.TipoVehiculo, Clave = "MOTO",      Multiplicador = 1.25m, Descripcion = "Motocicleta" },

                // Antecedentes (cantidad de siniestros, "4+" para 4 o mas)
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "0",  Multiplicador = 1.00m, Descripcion = "Sin siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "1",  Multiplicador = 1.10m, Descripcion = "1 siniestro" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "2",  Multiplicador = 1.25m, Descripcion = "2 siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "3",  Multiplicador = 1.50m, Descripcion = "3 siniestros" },
                new FactorRiesgo { Tipo = TipoFactor.Antecedentes, Clave = "4+", Multiplicador = 1.80m, Descripcion = "4 o mas siniestros" },

                // Historial (LIMPIO o CON_OBS, segun antecedentes negativos)
                new FactorRiesgo { Tipo = TipoFactor.Historial, Clave = "LIMPIO",  Multiplicador = 0.95m, Descripcion = "Historial sin observaciones" },
                new FactorRiesgo { Tipo = TipoFactor.Historial, Clave = "CON_OBS", Multiplicador = 1.10m, Descripcion = "Historial con observaciones" }
            };

            foreach (var f in factores)
            {
                Auditoria.AsignarCreacion(f);
                dal.Alta(f);
            }
        }

        private static void SeedDescuentos()
        {
            var dal = new DAL_Descuento();
            if (dal.Listar().Any()) return;

            var hoy = DateTime.Today;

            var descuentos = new[]
            {
                new Descuento
                {
                    Codigo = "PROMO_BIENVENIDA",
                    Nombre = "Promo Bienvenida",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 10m,
                    RequiereAprobacion = false,
                    Descripcion = "10% off en la primera contratacion."
                },
                new Descuento
                {
                    Codigo = "MULTIPLE_VEH",
                    Nombre = "Descuento Flota",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 15m,
                    RequiereAprobacion = false,
                    Descripcion = "15% off al asegurar 2 o mas vehiculos."
                },
                new Descuento
                {
                    Codigo = "FIDELIDAD",
                    Nombre = "Cliente Fidelizado",
                    Tipo = TipoDescuento.Porcentaje,
                    Valor = 5m,
                    RequiereAprobacion = false,
                    Descripcion = "5% off para renovaciones de clientes activos."
                },
                new Descuento
                {
                    Codigo = "PROMO_OTONO",
                    Nombre = "Promo Otono (monto fijo)",
                    Tipo = TipoDescuento.MontoFijo,
                    Valor = 5000m,
                    FechaInicioVigencia = hoy.AddMonths(-1),
                    FechaFinVigencia = hoy.AddMonths(2),
                    RequiereAprobacion = false,
                    Descripcion = "$5.000 off por temporada de otono."
                },
                new Descuento
                {
                    Codigo = "ESCALONADO_PREMIUM",
                    Nombre = "Escalonado Premium",
                    Tipo = TipoDescuento.Escalonado,
                    Valor = 8m,
                    ValorExtra = 4m,
                    MontoMinimo = 100000m,
                    RequiereAprobacion = true,
                    Descripcion = "8% base, 4% adicional sobre primas mayores a $100.000. Requiere aprobacion."
                }
            };

            foreach (var d in descuentos)
            {
                Auditoria.AsignarCreacion(d);
                dal.Alta(d);
            }
        }
    }
}
