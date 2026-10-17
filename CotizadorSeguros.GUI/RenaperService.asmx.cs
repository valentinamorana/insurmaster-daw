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
            Persona("278883337", "Carlos", "Rodriguez", new DateTime(1971, 11, 5), "M")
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
                return NoEncontrada(dni, "El numero de documento no corresponde a un registro del padron.");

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
                persona.Mensaje = "El titular figura como fallecido en el padron!!!";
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
