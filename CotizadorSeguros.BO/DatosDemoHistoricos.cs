#if DEBUG
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // SOLO DESARROLLO: no se compila en Release (#if DEBUG) y Global.asax la llama
    // tambien dentro de #if DEBUG, una sola vez (marca DatosDemoHistoricos = "1" en
    // Configuracion).
    //
    // Carga actividad "historica" para que el dashboard muestre los ultimos 6 meses:
    // clientes ficticios con sus vehiculos y, de julio a diciembre de 2026, cotizaciones
    // (6, 9, 11, 14, 17 y 20 por mes), ~60% emitidas y unos pocos endosos.
    //
    // Todo se crea con el flujo normal (BO_Cliente, BO_Vehiculo, BO_Cotizacion.Cotizar,
    // BO_Poliza), que valida, cifra y sella como siempre. Despues, cada cotizacion (y su
    // poliza, versiones y endosos) se mueve a su fecha con DAL_DatosDemo.ReubicarFechas,
    // dentro de VerificadorIntegridad.EscribirProtegido y re-sellando las filas.
    //
    // Se procesa en orden cronologico y cada registro se reubica apenas se crea: asi las
    // reglas que miran "hoy" (un vehiculo con poliza vigente no se puede volver a
    // cotizar) ven la historia tal como va quedando. Ademas se lleva en memoria hasta
    // cuando esta cubierto cada vehiculo, para no cotizar en julio un auto que en julio
    // tenia poliza aunque hoy ya no la tenga.
    //
    // No toca los clientes, vehiculos, cotizaciones ni polizas que ya existen (la semilla
    // de Juan Perez, Maria Gonzalez y Carlos Rodriguez): solo agrega.
    public static class DatosDemoHistoricos
    {
        public const string ClaveConfiguracion = "DatosDemoHistoricos";
        private const string ValorCargado = "1";
        private const string ModuloBitacora = "DatosDemo";
        private const string MensajeBitacora = "Carga de datos de demo históricos";

        // Los endosos exigen la patente ENDOSAR_POLIZA: se hacen como el supervisor de
        // la semilla, igual que si los hiciera el desde la pantalla.
        private const string UsuarioEndosos = "supervisor";
        private const string PatenteEndosos = CodigoPatente.EndosarPoliza;

        private const int Anio = 2026;
        // Mes -> cotizaciones del mes (tendencia creciente).
        private static readonly int[,] CotizacionesPorMes = { { 7, 6 }, { 8, 9 }, { 9, 11 }, { 10, 14 }, { 11, 17 }, { 12, 20 } };
        private const double ProporcionEmitidas = 0.6;
        private const int MesesRenovacion = 6;
        // Semilla fija: la carga sale igual cada vez (salvo el recorte en "ahora").
        private const int Semilla = 20260701;

        private static readonly string[] FormasPago = { "CONTADO", "MENSUAL", "TRIMESTRAL", "SEMESTRAL", "ANUAL" };

        // Mismas reglas que Vehiculos.aspx: autos ABC123 / AB123CD, motos 123ABC / A123BCD.
        private static readonly Regex RxPatenteAuto = new Regex("^([A-Z]{3}[0-9]{3}|[A-Z]{2}[0-9]{3}[A-Z]{2})$");
        private static readonly Regex RxPatenteMoto = new Regex("^([0-9]{3}[A-Z]{3}|[A-Z][0-9]{3}[A-Z]{3})$");
        private static readonly Regex RxMotor = new Regex(@"^[A-Za-z0-9\-\.]{5,30}$");
        private static readonly Regex RxChasis = new Regex("^[A-HJ-NPR-Za-hj-npr-z0-9]{11,17}$");
        private static readonly Regex RxFechaFin = new Regex(@"FechaFin=\d{4}-\d{2}-\d{2}");

        // ---------------- Datos ----------------
        // Personas ficticias: DNI de 8 digitos coherentes con su fecha de nacimiento
        // segun la tabla de tramos del padron simulado (un DNI de 33 millones nacio entre
        // 1990 y 1995), que no terminan en 00 (el padron los da por fallecidos).
        // Las mismas personas estan en BO/Identidad/PadronSimulado.cs (Fijos).
        private sealed class PersonaDemo
        {
            public PersonaDemo(string dni, string nombre, string apellido, DateTime nacimiento, string zona,
                               int siniestros, bool antecedentes, string direccion, string telefono, string email)
            {
                Dni = dni; Nombre = nombre; Apellido = apellido; Nacimiento = nacimiento; Zona = zona;
                Siniestros = siniestros; Antecedentes = antecedentes; Direccion = direccion; Telefono = telefono; Email = email;
            }
            public string Dni, Nombre, Apellido, Zona, Direccion, Telefono, Email;
            public DateTime Nacimiento;
            public int Siniestros;
            public bool Antecedentes;
        }

        // Cliente = indice en Personas. Marcas y modelos reales del mercado argentino.
        private sealed class VehiculoDemo
        {
            public VehiculoDemo(int cliente, string patente, string marca, string modelo, int anio, string tipo,
                                decimal valor, string motor, string chasis)
            {
                Cliente = cliente; Patente = patente; Marca = marca; Modelo = modelo; Anio = anio; Tipo = tipo;
                Valor = valor; Motor = motor; Chasis = chasis;
            }
            public int Cliente, Anio;
            public string Patente, Marca, Modelo, Tipo, Motor, Chasis;
            public decimal Valor;
            public bool EsMoto => Tipo == "MOTO";
        }

        private static readonly PersonaDemo[] Personas =
        {
            new PersonaDemo("33704440", "Lucía", "Ferreyra", new DateTime(1994, 2, 11), "CABA", 0, false, "Av Santa Fe 2417", "11-4823-1190", "l.ferreyra@example.com"),
            new PersonaDemo("28377109", "Martín", "Aguirre", new DateTime(1987, 6, 23), "CABA", 1, false, "Thames 1580", "11-4771-3342", "m.aguirre@example.com"),
            new PersonaDemo("38731598", "Sofía", "Benítez", new DateTime(1999, 10, 4), "CABA", 0, false, "Av Rivadavia 6120", "11-4632-5578", "s.benitez@example.com"),
            new PersonaDemo("24313359", "Federico", "Castro", new DateTime(1979, 1, 30), "CABA", 2, false, "Juramento 2235", "11-4784-9021", "f.castro@example.com"),
            new PersonaDemo("18872392", "Valeria", "Domínguez", new DateTime(1968, 5, 17), "CABA", 0, false, "Av Cabildo 3050", "11-4545-6613", "v.dominguez@example.com"),
            new PersonaDemo("40855667", "Gonzalo", "Herrera", new DateTime(2001, 8, 9), "CABA", 1, true, "Av Corrientes 4310", "11-4862-2047", "g.herrera@example.com"),
            new PersonaDemo("27535914", "Carla", "Medina", new DateTime(1985, 12, 2), "CABA", 0, false, "Humboldt 1945", "11-4899-7305", "c.medina@example.com"),
            new PersonaDemo("23004037", "Diego", "Acosta", new DateTime(1976, 3, 14), "GBA", 0, false, "Av Maipú 1220, Vicente López", "11-4796-2281", "d.acosta@example.com"),
            new PersonaDemo("31313072", "Romina", "Ruiz", new DateTime(1991, 7, 28), "GBA", 3, true, "Belgrano 455, Quilmes", "11-4253-8817", "r.ruiz@example.com"),
            new PersonaDemo("26667559", "Pablo", "Molina", new DateTime(1983, 11, 6), "GBA", 1, false, "Av Hipólito Yrigoyen 8920, Lomas de Zamora", "11-4244-6150", "p.molina@example.com"),
            new PersonaDemo("37173562", "Agustina", "Ortiz", new DateTime(1997, 4, 19), "GBA", 0, false, "Av Gaona 2780, Ramos Mejía", "11-4658-3326", "a.ortiz@example.com"),
            new PersonaDemo("16949263", "Sergio", "Navarro", new DateTime(1964, 9, 25), "GBA", 2, false, "Mitre 1340, San Isidro", "11-4743-5592", "s.navarro@example.com"),
            new PersonaDemo("29235570", "Florencia", "Godoy", new DateTime(1989, 1, 8), "GBA", 0, false, "Av del Libertador 15200, Martínez", "11-4792-1048", "f.godoy@example.com"),
            new PersonaDemo("41319855", "Emiliano", "Rojas", new DateTime(2002, 6, 30), "GBA", 1, false, "Av San Martín 3015, Caseros", "11-4716-9934", "e.rojas@example.com"),
            new PersonaDemo("25626364", "Daniela", "Vera", new DateTime(1981, 2, 13), "INTERIOR", 0, false, "Bv San Juan 870, Córdoba", "351-422-7781", "d.vera@example.com"),
            new PersonaDemo("21094487", "Ramiro", "Paz", new DateTime(1972, 8, 21), "INTERIOR", 1, false, "Córdoba 1650, Rosario", "341-447-2093", "r.paz@example.com"),
            new PersonaDemo("35388370", "Julieta", "Sosa", new DateTime(1995, 11, 27), "INTERIOR", 0, false, "Av San Martín 1120, Mendoza", "261-425-3368", "j.sosa@example.com"),
            new PersonaDemo("27939827", "Nicolás", "Peralta", new DateTime(1986, 4, 2), "INTERIOR", 3, false, "Calle 7 nro 1035, La Plata", "221-483-5509", "n.peralta@example.com"),
            new PersonaDemo("13862498", "Mariela", "Quiroga", new DateTime(1958, 10, 15), "INTERIOR", 0, false, "25 de Mayo 640, Santa Fe", "342-456-1127", "m.quiroga@example.com"),
            new PersonaDemo("22512441", "Luis", "Ibarra", new DateTime(1975, 12, 19), "RURAL", 0, false, "Ruta 5 km 214, Bragado", "2342-43-1856", "l.ibarra@example.com"),
            new PersonaDemo("30442686", "Laura", "Cabrera", new DateTime(1990, 3, 7), "RURAL", 1, false, "Camino Rural 12, Tandil", "249-444-6732", "l.cabrera@example.com"),
            new PersonaDemo("19357781", "Carlos", "Moreno", new DateTime(1969, 7, 11), "RURAL", 2, true, "Ruta 33 km 418, Rufino", "3382-42-9915", "c.moreno@example.com"),
        };

        private static readonly VehiculoDemo[] Vehiculos =
        {
            new VehiculoDemo(0, "AX582MC", "Volkswagen", "Polo", 2021, "FAMILIAR", 19500000m, "CFZ-304117", "9BWD4P6A0MA173204"),
            new VehiculoDemo(0, "C719AYW", "Honda", "Wave 110", 2022, "MOTO", 2100000m, "KC2-349406", "9C2L1X3H0NA181123"),
            new VehiculoDemo(1, "AD856JP", "Toyota", "Corolla", 2019, "SEDAN", 24000000m, "1ZR-394695", "8AJU8E0R0KA189042"),
            new VehiculoDemo(1, "AG993VH", "Ford", "Territory", 2023, "SUV", 38500000m, "DUR-439984", "8AFB5M7Y0PA196961"),
            new VehiculoDemo(2, "AK230FB", "Fiat", "Argo", 2020, "FAMILIAR", 14800000m, "FPW-485273", "8APJ2V4F0LA204880"),
            new VehiculoDemo(2, "AN367SV", "Renault", "Sandero", 2018, "FAMILIAR", 11300000m, "K4M-530562", "93YS9C1N0JA212799"),
            new VehiculoDemo(3, "AS504CN", "Chevrolet", "Cruze", 2018, "SEDAN", 18200000m, "SPE-575851", "9BGZ6K8W0JA220718"),
            new VehiculoDemo(3, "AV641NG", "Toyota", "Hilux", 2021, "CAMIONETA", 42000000m, "1ZR-621140", "8AJG3T5D0MA228637"),
            new VehiculoDemo(4, "AY778ZA", "Peugeot", "408", 2017, "SEDAN", 13900000m, "EP6-666429", "8ADP0A2L0HA236556"),
            new VehiculoDemo(4, "AB915KU", "Jeep", "Compass", 2022, "SUV", 39000000m, "TGR-711718", "988X7H9U0NA244475"),
            new VehiculoDemo(5, "N152EWM", "Yamaha", "FZ 25", 2021, "MOTO", 4600000m, "G3J-757007", "9C6E4R6B0MA252394"),
            new VehiculoDemo(6, "AH289GF", "Volkswagen", "T-Cross", 2022, "SUV", 27500000m, "CFZ-802296", "9BWM1Y3J0NA260313"),
            new VehiculoDemo(6, "AL426TZ", "Audi", "A3", 2019, "PREMIUM", 33000000m, "EA8-847585", "WAUV8F0S0KA268232"),
            new VehiculoDemo(7, "AP563DT", "Ford", "Ranger", 2020, "CAMIONETA", 34000000m, "DUR-892874", "8AFC5N7Z0LA276151"),
            new VehiculoDemo(7, "WTP700", "Renault", "Logan", 2014, "SEDAN", 7900000m, "K4M-938163", "93YK2W4G0EA284070"),
            new VehiculoDemo(8, "AW837AE", "Chevrolet", "Onix", 2019, "FAMILIAR", 12600000m, "SPE-983452", "9BGT9D1P0KA291989"),
            new VehiculoDemo(9, "MZL974", "Renault", "Kangoo", 2016, "COMERCIAL", 9800000m, "K4M-028741", "93YA6L8X0GA299908"),
            new VehiculoDemo(9, "AC211XS", "Fiat", "Cronos", 2021, "FAMILIAR", 16399999m, "FPW-074030", "8APH3U5E0MA307827"),
            new VehiculoDemo(10, "AF348HK", "Peugeot", "208", 2023, "FAMILIAR", 20900000m, "EP6-119319", "8ADR0B2M0PA315746"),
            new VehiculoDemo(10, "Z485JUD", "Motomel", "Skua 150", 2023, "MOTO", 1900000m, "MTM-164608", "8CMY7J9V0PA323665"),
            new VehiculoDemo(11, "VME622", "Toyota", "Etios", 2015, "SEDAN", 8600000m, "1ZR-209897", "8AJF4S6C0FA331584"),
            new VehiculoDemo(11, "AR759RR", "Hyundai", "Tucson", 2018, "SUV", 26000000m, "G4N-255186", "KMHN1Z3K0JA339503"),
            new VehiculoDemo(12, "AU896BJ", "Nissan", "Kicks", 2021, "SUV", 24700000m, "HR1-300475", "94DW8G0T0MA347422"),
            new VehiculoDemo(12, "GXM133", "Citroën", "C3", 2012, "FAMILIAR", 6400000m, "TU3-345764", "935D5P7A0CA355341"),
            new VehiculoDemo(13, "C270AYW", "Honda", "CG 150 Titan", 2020, "MOTO", 2800000m, "KC2-391053", "9C2L2X4H0LA363260"),
            new VehiculoDemo(14, "AD407JP", "Renault", "Duster", 2019, "SUV", 17300000m, "K4M-436342", "93YU9E1R0KA371179"),
            new VehiculoDemo(14, "UGV544", "Volkswagen", "Gol", 2013, "FAMILIAR", 6900000m, "CFZ-481631", "9BWB6M8Y0DA379098"),
            new VehiculoDemo(15, "AK681FB", "Volkswagen", "Amarok", 2020, "CAMIONETA", 36500000m, "CFZ-526920", "9BWJ3V5F0LA387017"),
            new VehiculoDemo(15, "KNS818", "Ford", "Focus", 2016, "SEDAN", 11200000m, "DUR-572209", "8AFS0C2N0GA394936"),
            new VehiculoDemo(16, "AS955CN", "Fiat", "Mobi", 2022, "FAMILIAR", 10400000m, "FPW-617498", "8APZ7K9W0NA402855"),
            new VehiculoDemo(16, "AV192NG", "Volkswagen", "Nivus", 2023, "SUV", 26100000m, "CFZ-662787", "9BWG4T6D0PA410774"),
            new VehiculoDemo(17, "AY329ZA", "Chevrolet", "Tracker", 2022, "SUV", 26800000m, "SPE-708076", "9BGP1A3L0NA418693"),
            new VehiculoDemo(17, "T466BKU", "Yamaha", "XTZ 250", 2019, "MOTO", 4200000m, "G3J-753365", "9C6X8H0U0KA426612"),
            new VehiculoDemo(18, "AE603WM", "Honda", "Civic", 2017, "SEDAN", 19000000m, "R18-798654", "93HE5R7B0HA434531"),
            new VehiculoDemo(18, "AH740GF", "Mercedes-Benz", "Clase C", 2018, "PREMIUM", 41000000m, "M27-843943", "8ACM2Y4J0JA442450"),
            new VehiculoDemo(19, "AL877TZ", "Toyota", "Hilux", 2017, "CAMIONETA", 29500000m, "1ZR-889232", "8AJV9F1S0HA450369"),
            new VehiculoDemo(19, "APD114", "Chevrolet", "S10", 2015, "CAMIONETA", 19800000m, "SPE-934521", "9BGC6N8Z0FA458288"),
            new VehiculoDemo(20, "AT251PL", "Kia", "Sportage", 2020, "SUV", 25400000m, "NU2-979810", "KNAK3W5G0LA466207"),
            new VehiculoDemo(20, "S388WAE", "Motomel", "S2 150", 2021, "MOTO", 1600000m, "MTM-025099", "8CMT0D2P0MA474126"),
            new VehiculoDemo(21, "MZL525", "Ford", "Ranger", 2014, "CAMIONETA", 17600000m, "DUR-070388", "8AFA7L9X0EA482045"),
            new VehiculoDemo(21, "AC662XS", "Fiat", "Strada", 2019, "COMERCIAL", 12900000m, "FPW-115677", "8APH4U6E0KA489964"),
        };

        // ---------------- Plan ----------------
        private enum TipoEndosoDemo { Ninguno, Renovar, Suspender, Cancelar }

        private sealed class Movimiento
        {
            public DateTime FechaCotizacion;
            public bool Emitir;
            public DateTime FechaEmision;
            public int Meses;
            public string FormaPago;
            public TipoEndosoDemo Endoso;
            public DateTime FechaEndoso;

            public DateTime InicioPoliza => FechaEmision.Date;
            public DateTime FinBase => InicioPoliza.AddMonths(Meses);
            public DateTime FinFinal => Endoso == TipoEndosoDemo.Renovar ? FinBase.AddMonths(MesesRenovacion) : FinBase;
        }

        private sealed class ClienteDemo
        {
            public Cliente Cliente;
            public List<Vehiculo> Vehiculos = new List<Vehiculo>();
        }

        private sealed class Catalogo
        {
            public Producto Auto, Comercial, Moto;
            public TipoCobertura Rc, TercerosPlata, TercerosOro, TodoRiesgoPlata, TodoRiesgoPremium;
            public int? DescuentoBienvenida, DescuentoFlota;
            public Usuario Supervisor;
        }

        private sealed class ActorDemo : IContextoUsuario
        {
            public ActorDemo(Usuario u) { UsuarioId = u.Id; NombreUsuario = u.NombreUsuario; }
            public int? UsuarioId { get; }
            public string NombreUsuario { get; }
            public string IpCliente => null;
        }

        // ---------------- API ----------------

        public static bool YaCargados() =>
            new DAL_Configuracion().Obtener(ClaveConfiguracion) == ValorCargado;

        // Lanza si algo no se puede hacer o si al final la verificacion de integridad da
        // alguna diferencia; en ese caso NO se guarda la marca. Lo que ya se habia creado
        // queda (cada alta es su propia transaccion en la BO): la proxima vez, la
        // comprobacion de DNIs lo detecta y no vuelve a cargar nada encima.
        public static void Cargar()
        {
            if (YaCargados()) return;

            // "Nunca en el futuro", con un margen.
            var limite = DateTime.Now.AddMinutes(-5);
            var rnd = new Random(Semilla);
            var plan = ArmarPlan(rnd, limite);
            var catalogo = Precondiciones();

            var boCliente = new BO_Cliente();
            var boSiniestro = new BO_Siniestro();
            var boVehiculo = new BO_Vehiculo();
            var boCotizacion = new BO_Cotizacion();
            var boPoliza = new BO_Poliza();

            // ---- Clientes y vehiculos (mismo camino que DatosSemilla: quedan Validado) ----
            var clientes = new List<ClienteDemo>();
            foreach (var p in Personas)
            {
                var c = new Cliente
                {
                    Dni = p.Dni, Nombre = p.Nombre, Apellido = p.Apellido, FechaNacimiento = p.Nacimiento,
                    Email = p.Email, Telefono = p.Telefono, Direccion = p.Direccion, CodigoPostal = p.Zona,
                    AntecedentesNegativos = p.Antecedentes
                };
                boCliente.AltaSinControlDePermiso(c);
                boSiniestro.RegistrarHistoricos(c.Id, p.Siniestros);
                clientes.Add(new ClienteDemo { Cliente = c });
            }
            foreach (var d in Vehiculos)
            {
                var v = new Vehiculo
                {
                    ClienteId = clientes[d.Cliente].Cliente.Id, Patente = d.Patente, Marca = d.Marca, Modelo = d.Modelo,
                    AnioFabricacion = d.Anio, TipoVehiculo = d.Tipo, ValorMercado = d.Valor,
                    NumeroMotor = d.Motor, NumeroChasis = d.Chasis
                };
                boVehiculo.AltaSinControlDePermiso(v);
                clientes[d.Cliente].Vehiculos.Add(v);
            }

            // ---- Cotizaciones, polizas y endosos, en orden cronologico ----
            // Vehiculo -> ultimo dia en que esta cubierto (en la historia que se arma).
            var cubiertoHasta = new Dictionary<int, DateTime>();
            int polizas = 0, endosos = 0;
            foreach (var m in plan)
            {
                var cliente = ElegirCliente(m, clientes, cubiertoHasta, rnd);
                var vehiculos = ElegirVehiculos(m, cliente, cubiertoHasta, rnd);
                var producto = ElegirProducto(cliente.Cliente, vehiculos, catalogo, rnd);
                var cobertura = ElegirCobertura(vehiculos, catalogo, rnd);
                var descuentos = new List<int>();
                if (vehiculos.Count > 1 && catalogo.DescuentoFlota.HasValue) descuentos.Add(catalogo.DescuentoFlota.Value);
                if (rnd.NextDouble() < 0.25 && catalogo.DescuentoBienvenida.HasValue) descuentos.Add(catalogo.DescuentoBienvenida.Value);

                var cotizacion = ConReintentoPorNumero(() => boCotizacion.CotizarSinControlDePermiso(cliente.Cliente.Id,
                    vehiculos.Select(v => v.Id).ToList(), producto.Id, cobertura.Id, m.Meses, descuentos), "UQ_Cotizacion_Numero");

                Poliza poliza = null;
                if (m.Emitir)
                {
                    poliza = ConReintentoPorNumero(() => boPoliza.EmitirSinControlDePermiso(cotizacion.Id, m.FormaPago, conCuotas: false), "UQ_Poliza_Numero");
                    polizas++;
                    if (m.Endoso != TipoEndosoDemo.Ninguno)
                    {
                        ComoUsuario(catalogo.Supervisor, () => Endosar(boPoliza, poliza.Id, m.Endoso));
                        endosos++;
                    }
                }

                Reubicar(m, cotizacion.Id, poliza?.Id, boPoliza);

                if (poliza != null)
                    foreach (var v in vehiculos)
                        cubiertoHasta[v.Id] = m.Endoso == TipoEndosoDemo.Cancelar ? m.FechaEndoso.Date : m.FinFinal;
            }

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, ModuloBitacora, MensajeBitacora, SeveridadBitacora.Info);

            var diferencias = VerificadorIntegridad.Verificar();
            if (diferencias.Count > 0)
                throw new InvalidOperationException("Datos de demo historicos: la verificacion de integridad dio " +
                    diferencias.Count + " diferencias, no se marca la carga como hecha: " + string.Join("; ", diferencias));

            new DAL_Configuracion().Guardar(ClaveConfiguracion, ValorCargado, null);
            Trace.TraceInformation($"[DatosDemoHistoricos] {Personas.Length} clientes, {Vehiculos.Length} vehiculos, " +
                                   $"{plan.Count} cotizaciones, {polizas} polizas, {endosos} endosos.");
        }

        // Siniestro rechazado de Maria Gonzalez (demo de alteracion por SQL). Una base nueva
        // ya lo trae de la semilla; una existente, migrada con el 014, lo recibe aca. Si ya
        // tiene alguno que no sea historico no se agrega nada (tambien despues de la demo,
        // con el rechazado cambiado a mano).
        public static void AsegurarSiniestroRechazado()
        {
            var maria = new DAL_Cliente().ObtenerPorDni("37843948");
            if (maria == null || !maria.Activo) return;
            if (new DAL_Siniestro().Listar(new FiltroSiniestro { ClienteId = maria.Id }).Any(s => !s.EsHistorico)) return;
            var poliza = new DAL_Poliza().Listar(incluirRelaciones: false)
                .FirstOrDefault(p => p.ClienteId == maria.Id && p.EstaVigente && !BO_Poliza.EstaVencida(p));
            if (poliza == null) return;
            var vehiculo = new DAL_Poliza().ObtenerPorId(poliza.Id).Vehiculos.FirstOrDefault(v => v.Activo);
            if (vehiculo != null) new BO_Siniestro().RegistrarRechazadoDeEjemplo(poliza.Id, vehiculo.VehiculoId);
        }

        // Poliza con cuotas vencidas, suspendida por mora (M-04), para mostrar que al pagarlas
        // se reactiva: mensual, emitida hace 75 dias, con la primera cuota paga y dos vencidas
        // (45 y 14 dias, mas o menos). Se crea una sola vez: despues la persona ya existe.
        private const string DniEnMora = "35128846";

        public static void AsegurarPolizaEnMora()
        {
            var dalCuota = new DAL_Cuota();
            dalCuota.UltimoNumero(0);   // sin el script 015 falla aca, antes de crear nada
            if (new DAL_Cliente().ObtenerPorDni(DniEnMora) != null) return;
            var catalogo = CatalogoEnMora();

            var cliente = new Cliente
            {
                Dni = DniEnMora, Nombre = "Nicolás", Apellido = "Paredes", FechaNacimiento = new DateTime(1990, 9, 12),
                Email = "n.paredes@example.com", Telefono = "11-4581-7720", Direccion = "Av San Martín 3320", CodigoPostal = "CABA"
            };
            new BO_Cliente().AltaSinControlDePermiso(cliente);
            var vehiculo = new Vehiculo
            {
                ClienteId = cliente.Id, Patente = "AF417KD", Marca = "Volkswagen", Modelo = "Polo", AnioFabricacion = 2021,
                TipoVehiculo = "FAMILIAR", ValorMercado = 18200000m, NumeroMotor = "CFZ-731905", NumeroChasis = "9BWD4P6A0MA519937"
            };
            new BO_Vehiculo().AltaSinControlDePermiso(vehiculo);

            var boPoliza = new BO_Poliza();
            var cotizacion = new BO_Cotizacion().CotizarSinControlDePermiso(cliente.Id, new List<int> { vehiculo.Id }, catalogo.Item1, catalogo.Item2, 12);
            var poliza = boPoliza.EmitirSinControlDePermiso(cotizacion.Id, "MENSUAL");
            var emision = DateTime.Today.AddDays(-75).AddHours(10);
            Reubicar(new Movimiento { FechaCotizacion = emision.AddHours(-1), FechaEmision = emision, Meses = 12, Emitir = true },
                cotizacion.Id, poliza.Id, boPoliza);
            new DAL_DatosDemo().ReubicarCuotas(poliza.Id, emision.Date);
            new BO_Cuota().ControlarMora(poliza.Id);
        }

        private static Tuple<int, int> CatalogoEnMora() => Tuple.Create(
            new DAL_Producto().Listar().First(p => p.Nombre == "Auto Particular Standard" && p.Activo).Id,
            new DAL_TipoCobertura().Listar().First(c => c.Nombre == "Terceros Completos Plata" && c.Activo).Id);

        // ---------------- Plan de fechas ----------------

        private static List<Movimiento> ArmarPlan(Random rnd, DateTime limite)
        {
            var plan = new List<Movimiento>();
            for (var i = 0; i < CotizacionesPorMes.GetLength(0); i++)
            {
                var desde = new DateTime(Anio, CotizacionesPorMes[i, 0], 1);
                var cantidad = CotizacionesPorMes[i, 1];
                if (desde > limite)
                    throw new InvalidOperationException($"Datos de demo historicos: {desde:MM/yyyy} todavia no empezo y las fechas no pueden quedar en el futuro.");
                var hasta = Min(desde.AddMonths(1).AddSeconds(-1), limite);
                var emitidas = (int)Math.Round(cantidad * ProporcionEmitidas, MidpointRounding.AwayFromZero);
                var cuales = new HashSet<int>(Enumerable.Range(0, cantidad).OrderBy(_ => rnd.Next()).Take(emitidas));
                for (var n = 0; n < cantidad; n++)
                    plan.Add(new Movimiento { FechaCotizacion = FechaHabil(rnd, desde, hasta), Emitir = cuales.Contains(n) });
            }
            plan = plan.OrderBy(m => m.FechaCotizacion).ToList();

            foreach (var m in plan)
            {
                if (m.Emitir)
                {
                    // Se emite dentro de los 10 dias (la cotizacion vale 15), nunca antes de cotizar.
                    var hasta = Min(m.FechaCotizacion.AddDays(10), limite);
                    m.FechaEmision = FechaHabil(rnd, Min(m.FechaCotizacion.AddMinutes(20), hasta), hasta);
                    // Jul-sep: polizas trimestrales (en diciembre ya vencieron y liberan el
                    // vehiculo); oct-dic: semestrales o anuales.
                    m.Meses = m.FechaCotizacion.Month <= 9 ? 3 : (rnd.Next(2) == 0 ? 6 : 12);
                    m.FormaPago = FormasPago[rnd.Next(FormasPago.Length)];
                }
                else m.Meses = new[] { 3, 6, 12 }[rnd.Next(3)];
            }

            // Pocos endosos, con fecha posterior a la emision y anterior al fin de la poliza.
            var inicioDiciembre = new DateTime(Anio, 12, 1);
            foreach (var m in Tomar(plan, rnd, 2, x => x.FechaEmision.Month <= 8))
            {
                m.Endoso = TipoEndosoDemo.Renovar;      // semestral emitida en jul/ago, renovada en diciembre
                m.Meses = 6;
                m.FechaEndoso = FechaHabil(rnd, Max(inicioDiciembre, m.FechaEmision.AddDays(60)), limite);
            }
            foreach (var m in Tomar(plan, rnd, 2, x => x.FechaCotizacion.Month >= 9 && x.FechaCotizacion.Month <= 10))
            {
                m.Endoso = TipoEndosoDemo.Cancelar;
                m.FechaEndoso = FechaHabil(rnd, m.FechaEmision.AddDays(15), Min(m.FechaEmision.AddDays(45), limite));
            }
            foreach (var m in Tomar(plan, rnd, 2, x => x.FechaCotizacion.Month >= 10 && x.FechaCotizacion.Month <= 11
                                                   && x.FechaEmision.AddDays(20) <= limite))
            {
                m.Endoso = TipoEndosoDemo.Suspender;
                m.FechaEndoso = FechaHabil(rnd, m.FechaEmision.AddDays(20), Min(m.FechaEmision.AddDays(50), limite));
            }

            foreach (var m in plan.Where(x => x.Emitir))
            {
                if (m.FechaEmision < m.FechaCotizacion || m.FechaEmision > limite)
                    throw new InvalidOperationException("Datos de demo historicos: fecha de emision fuera de rango.");
                if (m.Endoso != TipoEndosoDemo.Ninguno && (m.FechaEndoso < m.FechaEmision || m.FechaEndoso > limite || m.FechaEndoso.Date >= m.FinBase))
                    throw new InvalidOperationException("Datos de demo historicos: fecha de endoso fuera de rango.");
            }
            return plan;
        }

        private static IEnumerable<Movimiento> Tomar(List<Movimiento> plan, Random rnd, int cantidad, Func<Movimiento, bool> condicion) =>
            plan.Where(m => m.Emitir && m.Endoso == TipoEndosoDemo.Ninguno && condicion(m))
                .OrderBy(_ => rnd.Next()).Take(cantidad).ToList();

        // Un dia al azar entre desde y hasta, en horario de oficina (9 a 19 h), recortado al rango.
        private static DateTime FechaHabil(Random rnd, DateTime desde, DateTime hasta)
        {
            if (hasta <= desde) return Segundos(desde);
            var dias = (hasta.Date - desde.Date).Days;
            var fecha = desde.Date.AddDays(rnd.Next(dias + 1))
                .AddHours(rnd.Next(9, 19)).AddMinutes(rnd.Next(60)).AddSeconds(rnd.Next(60));
            if (fecha < desde) fecha = desde.AddMinutes(rnd.Next(1, 90));
            if (fecha > hasta) fecha = hasta.AddMinutes(-rnd.Next(1, 90));
            if (fecha < desde) fecha = desde;
            return Segundos(fecha);
        }

        // Sin fracciones de segundo: las columnas DATETIME redondean a 1/300 s.
        private static DateTime Segundos(DateTime f) => new DateTime(f.Year, f.Month, f.Day, f.Hour, f.Minute, f.Second);

        private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
        private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

        // ---------------- Precondiciones ----------------

        private static Catalogo Precondiciones()
        {
            // No se carga nada sobre una base que ya tiene diferencias: al final no se
            // podria distinguir si las causo la carga.
            var previas = VerificadorIntegridad.Verificar();
            if (previas.Count > 0)
                throw new InvalidOperationException("Datos de demo historicos: la base ya tiene diferencias de integridad (" +
                    string.Join("; ", previas) + "). No se carga nada.");

            var productos = new DAL_Producto().Listar();
            var coberturas = new DAL_TipoCobertura().Listar();
            Producto P(string nombre) => productos.FirstOrDefault(x => x.Nombre == nombre && x.Activo)
                ?? throw new InvalidOperationException("Datos de demo historicos: falta el producto de la semilla '" + nombre + "'.");
            TipoCobertura C(string nombre) => coberturas.FirstOrDefault(x => x.Nombre == nombre && x.Activo)
                ?? throw new InvalidOperationException("Datos de demo historicos: falta la cobertura de la semilla '" + nombre + "'.");
            var descuentos = new DAL_Descuento().Listar();

            var supervisor = new DAL_Usuario().ObtenerPorNombre(UsuarioEndosos);
            if (supervisor == null || !supervisor.Activo || !supervisor.TienePatente(PatenteEndosos))
                throw new InvalidOperationException($"Datos de demo historicos: hace falta el usuario '{UsuarioEndosos}' activo y con {PatenteEndosos} para los endosos.");

            // Ninguna persona ni patente de la carga puede existir: si existe, es una carga
            // anterior que no termino (o datos cargados a mano) y no se carga encima.
            var dalCliente = new DAL_Cliente();
            foreach (var p in Personas)
                if (dalCliente.ObtenerPorDni(p.Dni) != null)
                    throw new InvalidOperationException($"Datos de demo historicos: el DNI {p.Dni} ya existe. Si es de una carga anterior incompleta, restaura un backup o recrea la base.");
            var dalVehiculo = new DAL_Vehiculo();
            foreach (var v in Vehiculos)
            {
                if (dalVehiculo.ObtenerPorPatente(v.Patente) != null)
                    throw new InvalidOperationException($"Datos de demo historicos: la patente {v.Patente} ya existe.");
                if (!(v.EsMoto ? RxPatenteMoto : RxPatenteAuto).IsMatch(v.Patente) || !RxMotor.IsMatch(v.Motor) || !RxChasis.IsMatch(v.Chasis))
                    throw new InvalidOperationException($"Datos de demo historicos: patente, motor o chasis invalido en {v.Patente}.");
            }

            return new Catalogo
            {
                Auto = P("Auto Particular Standard"), Comercial = P("Auto Comercial Flota"), Moto = P("Moto Standard"),
                Rc = C("RC Basica"), TercerosPlata = C("Terceros Completos Plata"), TercerosOro = C("Terceros Completos Oro"),
                TodoRiesgoPlata = C("Todo Riesgo Plata"), TodoRiesgoPremium = C("Todo Riesgo Premium"),
                DescuentoBienvenida = descuentos.FirstOrDefault(d => d.Codigo == "PROMO_BIENVENIDA" && d.Activo && !d.RequiereAprobacion)?.Id,
                DescuentoFlota = descuentos.FirstOrDefault(d => d.Codigo == "MULTIPLE_VEH" && d.Activo && !d.RequiereAprobacion)?.Id,
                Supervisor = supervisor
            };
        }

        // ---------------- Eleccion de cliente, vehiculos, producto y cobertura ----------------

        private static bool Libre(Vehiculo v, DateTime fecha, Dictionary<int, DateTime> cubiertoHasta) =>
            !cubiertoHasta.TryGetValue(v.Id, out var hasta) || hasta < fecha.Date;

        private static ClienteDemo ElegirCliente(Movimiento m, List<ClienteDemo> clientes, Dictionary<int, DateTime> cubiertoHasta, Random rnd)
        {
            var conLibres = clientes.Where(c => c.Vehiculos.Any(v => Libre(v, m.FechaCotizacion, cubiertoHasta))).ToList();
            if (conLibres.Count == 0)
                throw new InvalidOperationException($"Datos de demo historicos: no queda ningun vehiculo sin poliza el {m.FechaCotizacion:dd/MM/yyyy}.");
            return conLibres[rnd.Next(conLibres.Count)];
        }

        private static List<Vehiculo> ElegirVehiculos(Movimiento m, ClienteDemo cliente, Dictionary<int, DateTime> cubiertoHasta, Random rnd)
        {
            var libres = cliente.Vehiculos.Where(v => Libre(v, m.FechaCotizacion, cubiertoHasta)).ToList();
            var autos = libres.Where(v => v.TipoVehiculo != "MOTO").ToList();
            // Algunas cotizaciones de flota (dos autos del mismo cliente), solo entre las
            // que no se emiten: una poliza de flota ocupa dos vehiculos y en diciembre,
            // con las polizas de oct-dic vigentes, no alcanzarian para seguir cotizando.
            if (!m.Emitir && autos.Count >= 2 && rnd.NextDouble() < 0.35) return autos.Take(2).ToList();
            return new List<Vehiculo> { libres[rnd.Next(libres.Count)] };
        }

        private static Producto ElegirProducto(Cliente cliente, List<Vehiculo> vehiculos, Catalogo cat, Random rnd)
        {
            bool Admite(Producto p) => cliente.Edad >= p.EdadMinima && cliente.Edad <= p.EdadMaxima
                                       && vehiculos.All(v => v.AnioFabricacion >= p.AnioMinimoVehiculo);
            if (vehiculos[0].TipoVehiculo == "MOTO") return cat.Moto;
            var comercial = vehiculos.Count > 1
                || ((vehiculos[0].TipoVehiculo == "COMERCIAL" || vehiculos[0].TipoVehiculo == "CAMIONETA") && rnd.NextDouble() < 0.5);
            return comercial && Admite(cat.Comercial) ? cat.Comercial : cat.Auto;
        }

        private static TipoCobertura ElegirCobertura(List<Vehiculo> vehiculos, Catalogo cat, Random rnd)
        {
            var r = rnd.NextDouble();
            if (vehiculos[0].TipoVehiculo == "MOTO") return r < 0.6 ? cat.Rc : cat.TercerosPlata;
            if (r < 0.20) return cat.Rc;
            if (r < 0.50) return cat.TercerosPlata;
            if (r < 0.70) return cat.TercerosOro;
            if (r < 0.90) return cat.TodoRiesgoPlata;
            return cat.TodoRiesgoPremium;
        }

        // ---------------- Endosos ----------------

        private static void Endosar(BO_Poliza bo, int polizaId, TipoEndosoDemo tipo)
        {
            switch (tipo)
            {
                case TipoEndosoDemo.Renovar: bo.Renovar(polizaId, MesesRenovacion); break;
                case TipoEndosoDemo.Suspender: bo.Suspender(polizaId, "Falta de pago de la cuota"); break;
                case TipoEndosoDemo.Cancelar: bo.Cancelar(polizaId, "Venta del vehículo"); break;
            }
        }

        // Opera como el usuario indicado y despues deja el contexto como estaba.
        private static void ComoUsuario(Usuario usuario, Action accion)
        {
            var anterior = ContextoUsuario.Proveedor;
            ContextoUsuario.Configurar(new ActorDemo(usuario));
            try { accion(); }
            finally { ContextoUsuario.Configurar(anterior); }
        }

        // ---------------- Reubicacion en el tiempo ----------------

        private static void Reubicar(Movimiento m, int cotizacionId, int? polizaId, BO_Poliza boPoliza)
        {
            var cotizacion = new DAL_Cotizacion().ObtenerPorId(cotizacionId, incluirRelaciones: false);
            // Conserva la validez de la cotizacion (VigenteHasta = fecha + 15 dias).
            var diasValidez = (cotizacion.VigenteHasta.Date - cotizacion.Fecha.Date).Days;
            var r = new ReubicacionDemo
            {
                CotizacionId = cotizacionId,
                FechaCotizacion = m.FechaCotizacion,
                VigenteHasta = m.FechaCotizacion.Date.AddDays(diasValidez),
                FechaModificacionCotizacion = polizaId.HasValue ? m.FechaEmision : (DateTime?)null
            };

            List<PolizaVersion> versiones = null;
            if (polizaId.HasValue)
            {
                var hayEndoso = m.Endoso != TipoEndosoDemo.Ninguno;
                r.PolizaId = polizaId;
                r.FechaEmision = m.FechaEmision;
                r.FechaInicio = m.InicioPoliza;
                r.FechaFin = m.FinFinal;
                r.FechaActivacion = m.FechaEmision;
                r.FechaSuspension = m.Endoso == TipoEndosoDemo.Suspender ? m.FechaEndoso : (DateTime?)null;
                r.FechaCancelacion = m.Endoso == TipoEndosoDemo.Cancelar ? m.FechaEndoso : (DateTime?)null;
                r.FechaModificacionPoliza = hayEndoso ? m.FechaEndoso : (DateTime?)null;

                // Revision 0 = emision; revision 1 = el endoso, si hubo.
                versiones = boPoliza.ListarVersiones(polizaId.Value).OrderBy(v => v.NumeroRevision).ToList();
                var endosos = boPoliza.ListarEndosos(polizaId.Value).OrderBy(e => e.Id).ToList();
                var esperadas = hayEndoso ? 2 : 1;
                if (versiones.Count != esperadas || endosos.Count != esperadas)
                    throw new InvalidOperationException($"Datos de demo historicos: la poliza #{polizaId} tiene {versiones.Count} versiones y {endosos.Count} endosos (se esperaban {esperadas}).");

                r.Versiones.Add(new VersionReubicada
                {
                    Id = versiones[0].Id, FechaVigencia = m.InicioPoliza, FechaInicio = m.InicioPoliza,
                    FechaFin = m.FinBase, FechaCreacion = m.FechaEmision
                });
                r.Endosos.Add(new EndosoReubicado { Id = endosos[0].Id, FechaEndoso = m.FechaEmision });

                if (hayEndoso)
                {
                    r.Versiones.Add(new VersionReubicada
                    {
                        Id = versiones[1].Id, FechaVigencia = m.FechaEndoso.Date, FechaInicio = m.InicioPoliza,
                        FechaFin = m.FinFinal, FechaCreacion = m.FechaEndoso
                    });
                    var endoso = new EndosoReubicado { Id = endosos[1].Id, FechaEndoso = m.FechaEndoso };
                    // La renovacion deja escrito el fin anterior y el nuevo.
                    if (m.Endoso == TipoEndosoDemo.Renovar)
                    {
                        endoso.DatosAnteriores = ConFechaFin(endosos[1].DatosAnteriores, m.FinBase);
                        endoso.DatosNuevos = ConFechaFin(endosos[1].DatosNuevos, m.FinFinal);
                    }
                    r.Endosos.Add(endoso);
                }
            }

            // Fila + DVH + DVV en una transaccion, con el lock de las tres tablas de DVH
            // propio en el orden de siempre (EndosoPoliza lo toma el DAL, como al emitir).
            VerificadorIntegridad.EscribirProtegido(() =>
            {
                new DAL_DatosDemo().ReubicarFechas(r);
                VerificadorIntegridad.SellarCotizacion(cotizacionId);
                if (polizaId.HasValue)
                {
                    VerificadorIntegridad.SellarPoliza(polizaId.Value);
                    foreach (var v in versiones) VerificadorIntegridad.SellarPolizaVersion(v.Id);
                }
            }, VerificadorIntegridad.TablaCotizacion, VerificadorIntegridad.TablaPoliza, VerificadorIntegridad.TablaPolizaVersion);
        }

        private static string ConFechaFin(string texto, DateTime fin) =>
            texto == null ? null
                : RxFechaFin.Replace(texto, "FechaFin=" + fin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        // Los numeros de cotizacion y de poliza llevan la hora al segundo y 3 cifras al
        // azar, y son UNIQUE: creando decenas por segundo pueden repetirse. Solo ante esa
        // violacion se reintenta (la BO ya hizo rollback de ese alta).
        private static T ConReintentoPorNumero<T>(Func<T> alta, string restriccion)
        {
            for (var intento = 1; ; intento++)
            {
                try { return alta(); }
                catch (SqlException ex) when (intento < 5 && (ex.Number == 2627 || ex.Number == 2601) && ex.Message.Contains(restriccion))
                {
                    Thread.Sleep(1100);
                }
            }
        }
    }
}
#endif
