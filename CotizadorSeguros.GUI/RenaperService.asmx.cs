using System;
using System.Web.Services;

namespace CotizadorSeguros.GUI
{
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class RenaperService : System.Web.Services.WebService
    {
        [WebMethod(Description = "Devuelve los datos de identidad asociados a un numero de documento.")]
        public PersonaRenaper ConsultarPersona(string dni)
        {
            return PadronMock.Buscar(dni);
        }
    }

    public class PersonaRenaper
    {
        public bool Encontrada;
        public string Dni;
        public string Nombre;
        public string Apellido;
        public DateTime FechaNacimiento;
        public string Sexo;
        public string Nacionalidad;
        public bool Fallecido;
        public string Mensaje;
    }

    internal static class PadronMock
    {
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

        private static readonly PersonaRenaper[] Fijos =
        {
            Persona("304567899", "Juan", "Perez", new DateTime(1991, 3, 15), "M"),
            Persona("201112222", "Maria", "Gonzalez", new DateTime(1998, 7, 20), "F"),
            Persona("278883337", "Carlos", "Rodriguez", new DateTime(1971, 11, 5), "M"),

            // Personas ficticias de los datos de demo historicos (BO/DatosDemoHistoricos.cs,
            // solo se cargan en Debug). Tienen que coincidir con las de esa clase: sin esto
            // el padron simulado inventaba otro nombre y otra fecha para sus DNI.
            Persona("9901472583", "Lucía", "Ferreyra", new DateTime(1994, 2, 11), "F"),
            Persona("9902583614", "Martín", "Aguirre", new DateTime(1987, 6, 23), "M"),
            Persona("9903694725", "Sofía", "Benítez", new DateTime(1999, 10, 4), "F"),
            Persona("9904715836", "Federico", "Castro", new DateTime(1979, 1, 30), "M"),
            Persona("9905826947", "Valeria", "Domínguez", new DateTime(1968, 5, 17), "F"),
            Persona("9906937158", "Gonzalo", "Herrera", new DateTime(2001, 8, 9), "M"),
            Persona("9907148269", "Carla", "Medina", new DateTime(1985, 12, 2), "F"),
            Persona("9908259371", "Diego", "Acosta", new DateTime(1976, 3, 14), "M"),
            Persona("9909361482", "Romina", "Ruiz", new DateTime(1991, 7, 28), "F"),
            Persona("9910472593", "Pablo", "Molina", new DateTime(1983, 11, 6), "M"),
            Persona("9911583614", "Agustina", "Ortiz", new DateTime(1997, 4, 19), "F"),
            Persona("9912694725", "Sergio", "Navarro", new DateTime(1964, 9, 25), "M"),
            Persona("9913715836", "Florencia", "Godoy", new DateTime(1989, 1, 8), "F"),
            Persona("9914826947", "Emiliano", "Rojas", new DateTime(2002, 6, 30), "M"),
            Persona("9915937158", "Daniela", "Vera", new DateTime(1981, 2, 13), "F"),
            Persona("9916148269", "Ramiro", "Paz", new DateTime(1972, 8, 21), "M"),
            Persona("9917259371", "Julieta", "Sosa", new DateTime(1995, 11, 27), "F"),
            Persona("9918361482", "Nicolás", "Peralta", new DateTime(1986, 4, 2), "M"),
            Persona("9919472593", "Mariela", "Quiroga", new DateTime(1958, 10, 15), "F"),
            Persona("9920583614", "Luis", "Ibarra", new DateTime(1975, 12, 19), "M"),
            Persona("9921694725", "Laura", "Cabrera", new DateTime(1990, 3, 7), "F"),
            Persona("9922715836", "Carlos", "Moreno", new DateTime(1969, 7, 11), "M")
        };

        // Mismo rango que acepta el formulario de clientes (^\d{8,10}$).
        private const int LargoDniMinimo = 8;
        private const int LargoDniMaximo = 10;

        public static PersonaRenaper Buscar(string dni)
        {
            var numero = Normalizar(dni);

            // El padron simulado trabaja con documentos de 8 a 10 digitos.
            // Cualquier otro largo no figura.
            if (numero.Length < LargoDniMinimo || numero.Length > LargoDniMaximo)
                return NoEncontrada(dni, "El número de documento no corresponde a un registro del padrón.");

            foreach (var p in Fijos)
                if (p.Dni == numero) return p;

            return Generar(numero);
        }

        private static string Normalizar(string dni)
        {
            if (string.IsNullOrEmpty(dni)) return "";
            var limpio = new System.Text.StringBuilder();
            foreach (var c in dni)
                if (char.IsDigit(c)) limpio.Append(c);
            return limpio.ToString();
        }

        private static PersonaRenaper Generar(string numero)
        {
            long valor = long.Parse(numero);

            bool femenino = valor % 2 == 0;
            var nombres = femenino ? NombresF : NombresM;

            var persona = Persona(
                numero,
                nombres[(int)(valor % nombres.Length)],
                Apellidos[(int)((valor / 7) % Apellidos.Length)],
                new DateTime(
                    1950 + (int)(valor % 56),
                    1 + (int)((valor / 3) % 12),
                    1 + (int)((valor / 11) % 28)),
                femenino ? "F" : "M");


            if (valor % 100 == 0)
            {
                persona.Fallecido = true;
                persona.Mensaje = "El titular figura como fallecido en el padrón.";
            }

            return persona;
        }

        private static PersonaRenaper Persona(string dni, string nombre, string apellido, DateTime nacimiento, string sexo)
        {
            return new PersonaRenaper
            {
                Encontrada = true,
                Dni = dni,
                Nombre = nombre,
                Apellido = apellido,
                FechaNacimiento = nacimiento,
                Sexo = sexo,
                Nacionalidad = "ARGENTINA",
                Fallecido = false,
                Mensaje = ""
            };
        }

        private static PersonaRenaper NoEncontrada(string dni, string mensaje)
        {
            return new PersonaRenaper
            {
                Encontrada = false,
                Dni = dni ?? "",
                Nombre = "",
                Apellido = "",
                FechaNacimiento = DateTime.MinValue,
                Sexo = "",
                Nacionalidad = "",
                Fallecido = false,
                Mensaje = mensaje
            };
        }
    }
}
