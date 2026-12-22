using System;
using System.Collections.Generic;
using System.Text;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Identidad
{
    // Padron simulado (RF-05). Lo sirve RenaperService.asmx por SOAP y lo usan las
    // pruebas directamente. Nunca hay datos reales: todo sale del numero de DNI.
    //
    // Reglas:
    //  - El ano de nacimiento sale de la tabla de tramos de abajo (unico lugar donde
    //    esta): un DNI de 44 millones nacio entre 2000 y 2008. Dentro del tramo el ano
    //    es proporcional a la posicion del DNI, asi que es siempre el mismo.
    //  - Un DNI entre 60 y 70 millones, o menor a 10 millones, no figura.
    //  - Sexo por paridad (par = F), nombre y apellido de las listas, fallecido si
    //    termina en 00.
    //  - Las personas de Fijos (clientes de la semilla y de los datos de demo)
    //    devuelven sus datos; sus DNI respetan la tabla.
    public sealed class PadronSimulado : IServicioIdentidad
    {
        public static readonly PadronSimulado Instancia = new PadronSimulado();

        public PersonaIdentidad ConsultarPersona(string dni) => Buscar(dni);

        // Tramo de DNI (en millones, [Desde, Hasta)) -> anos de nacimiento [AnioDesde, AnioHasta].
        public sealed class Tramo
        {
            public Tramo(int desdeMillones, int hastaMillones, int anioDesde, int anioHasta)
            {
                Desde = desdeMillones * 1000000L;
                Hasta = hastaMillones * 1000000L;
                AnioDesde = anioDesde;
                AnioHasta = anioHasta;
            }
            public long Desde { get; }
            public long Hasta { get; }
            public int AnioDesde { get; }
            public int AnioHasta { get; }
        }

        // La tabla del requerimiento. "70 en adelante" se toma como 70 a 100 millones
        // (todo DNI de 8 digitos); los de 9 o 10 digitos se reducen a ese tramo con el
        // resto de dividir por 30 millones. Se corta en 2025 para que ninguna fecha
        // generada quede en el futuro.
        public static readonly IReadOnlyList<Tramo> Tramos = new[]
        {
            new Tramo(10, 15, 1950, 1960),
            new Tramo(15, 20, 1960, 1970),
            new Tramo(20, 25, 1970, 1980),
            new Tramo(25, 30, 1980, 1990),
            new Tramo(30, 35, 1990, 1995),
            new Tramo(35, 40, 1995, 2000),
            new Tramo(40, 45, 2000, 2008),
            new Tramo(45, 50, 2008, 2013),
            new Tramo(50, 55, 2013, 2017),
            new Tramo(55, 60, 2017, 2023),
            new Tramo(70, 100, 2023, 2025)
        };

        // Ano de nacimiento para un DNI, o null si el DNI no figura en el padron.
        public static int? AnioNacimiento(long valor)
        {
            if (valor >= 100000000L) valor = 70000000L + (valor - 70000000L) % 30000000L;
            foreach (var t in Tramos)
            {
                if (valor < t.Desde || valor >= t.Hasta) continue;
                var anios = t.AnioHasta - t.AnioDesde + 1;
                var anio = t.AnioDesde + (int)((valor - t.Desde) * anios / (t.Hasta - t.Desde));
                return Math.Min(anio, t.AnioHasta);
            }
            return null;
        }

        private static readonly string[] NombresM =
        {
            "Juan", "Carlos", "Martin", "Diego", "Luis", "Pablo", "Sergio",
            "Federico", "Ramiro", "Emiliano", "Gonzalo", "Nicolas"
        };

        private static readonly string[] NombresF =
        {
            "Maria", "Laura", "Lucia", "Sofia", "Valeria", "Carla", "Romina",
            "Agustina", "Mariela", "Florencia", "Daniela", "Julieta"
        };

        private static readonly string[] Apellidos =
        {
            "Gomez", "Fernandez", "Lopez", "Martinez", "Sosa", "Romero", "Alvarez",
            "Benitez", "Quiroga", "Ibarra", "Peralta", "Cabrera", "Moreno", "Vega"
        };

        // Clientes de la semilla (DatosSemilla) y personas de los datos de demo
        // (DatosDemoHistoricos, solo Debug): tienen que coincidir con esas clases.
        private static readonly PersonaIdentidad[] Fijos =
        {
            Persona("31163703", "Juan", "Perez", new DateTime(1991, 3, 15), "M"),
            Persona("37843948", "Maria", "Gonzalez", new DateTime(1998, 7, 20), "F"),
            Persona("20622679", "Carlos", "Rodriguez", new DateTime(1971, 11, 5), "M"),

            Persona("33704440", "Lucía", "Ferreyra", new DateTime(1994, 2, 11), "F"),
            Persona("28377109", "Martín", "Aguirre", new DateTime(1987, 6, 23), "M"),
            Persona("38731598", "Sofía", "Benítez", new DateTime(1999, 10, 4), "F"),
            Persona("24313359", "Federico", "Castro", new DateTime(1979, 1, 30), "M"),
            Persona("18872392", "Valeria", "Domínguez", new DateTime(1968, 5, 17), "F"),
            Persona("40855667", "Gonzalo", "Herrera", new DateTime(2001, 8, 9), "M"),
            Persona("27535914", "Carla", "Medina", new DateTime(1985, 12, 2), "F"),
            Persona("23004037", "Diego", "Acosta", new DateTime(1976, 3, 14), "M"),
            Persona("31313072", "Romina", "Ruiz", new DateTime(1991, 7, 28), "F"),
            Persona("26667559", "Pablo", "Molina", new DateTime(1983, 11, 6), "M"),
            Persona("37173562", "Agustina", "Ortiz", new DateTime(1997, 4, 19), "F"),
            Persona("16949263", "Sergio", "Navarro", new DateTime(1964, 9, 25), "M"),
            Persona("29235570", "Florencia", "Godoy", new DateTime(1989, 1, 8), "F"),
            Persona("41319855", "Emiliano", "Rojas", new DateTime(2002, 6, 30), "M"),
            Persona("25626364", "Daniela", "Vera", new DateTime(1981, 2, 13), "F"),
            Persona("21094487", "Ramiro", "Paz", new DateTime(1972, 8, 21), "M"),
            Persona("35388370", "Julieta", "Sosa", new DateTime(1995, 11, 27), "F"),
            Persona("27939827", "Nicolás", "Peralta", new DateTime(1986, 4, 2), "M"),
            Persona("13862498", "Mariela", "Quiroga", new DateTime(1958, 10, 15), "F"),
            Persona("22512441", "Luis", "Ibarra", new DateTime(1975, 12, 19), "M"),
            Persona("30442686", "Laura", "Cabrera", new DateTime(1990, 3, 7), "F"),
            Persona("19357781", "Carlos", "Moreno", new DateTime(1969, 7, 11), "M")
        };

        // Mismo rango que acepta el formulario de clientes (^\d{8,10}$).
        private const int LargoDniMinimo = 8;
        private const int LargoDniMaximo = 10;

        public const string MensajeNoEncontrado = "El número de documento no corresponde a un registro del padrón.";
        public const string MensajeFallecido = "El titular figura como fallecido en el padrón.";

        public static PersonaIdentidad Buscar(string dni)
        {
            var numero = Normalizar(dni);
            if (numero.Length < LargoDniMinimo || numero.Length > LargoDniMaximo)
                return NoEncontrada(dni);

            foreach (var p in Fijos)
                if (p.Dni == numero) return Copia(p);

            var valor = long.Parse(numero);
            var anio = AnioNacimiento(valor);
            if (!anio.HasValue) return NoEncontrada(dni);
            return Generar(numero, valor, anio.Value);
        }

        private static string Normalizar(string dni)
        {
            if (string.IsNullOrEmpty(dni)) return "";
            var limpio = new StringBuilder();
            foreach (var c in dni)
                if (c >= '0' && c <= '9') limpio.Append(c);
            return limpio.ToString();
        }

        private static PersonaIdentidad Generar(string numero, long valor, int anio)
        {
            bool femenino = valor % 2 == 0;
            var nombres = femenino ? NombresF : NombresM;

            var persona = Persona(
                numero,
                nombres[(int)(valor % nombres.Length)],
                Apellidos[(int)((valor / 7) % Apellidos.Length)],
                new DateTime(anio, 1 + (int)((valor / 3) % 12), 1 + (int)((valor / 11) % 28)),
                femenino ? "F" : "M");

            if (valor % 100 == 0)
            {
                persona.Fallecido = true;
                persona.Mensaje = MensajeFallecido;
            }
            return persona;
        }

        private static PersonaIdentidad Persona(string dni, string nombre, string apellido, DateTime nacimiento, string sexo) =>
            new PersonaIdentidad
            {
                Encontrada = true, Dni = dni, Nombre = nombre, Apellido = apellido,
                FechaNacimiento = nacimiento, Sexo = sexo, Nacionalidad = "ARGENTINA",
                Fallecido = false, Mensaje = ""
            };

        // Los fijos se devuelven copiados: quien recibe la persona no puede cambiar el padron.
        private static PersonaIdentidad Copia(PersonaIdentidad p) =>
            Persona(p.Dni, p.Nombre, p.Apellido, p.FechaNacimiento, p.Sexo);

        private static PersonaIdentidad NoEncontrada(string dni) =>
            new PersonaIdentidad
            {
                Encontrada = false, Dni = dni ?? "", Nombre = "", Apellido = "",
                FechaNacimiento = DateTime.MinValue, Sexo = "", Nacionalidad = "",
                Fallecido = false, Mensaje = MensajeNoEncontrado
            };
    }
}
