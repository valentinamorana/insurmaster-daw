using System;

namespace CotizadorSeguros.Entity
{
    // Datos de identidad que devuelve el padron (RF-05). Es el resultado del servicio
    // de identidad, sin depender del proxy SOAP que lo trae.
    public class PersonaIdentidad
    {
        public bool Encontrada { get; set; }
        public string Dni { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public DateTime FechaNacimiento { get; set; }
        public string Sexo { get; set; }
        public string Nacionalidad { get; set; }
        public bool Fallecido { get; set; }
        public string Mensaje { get; set; }
    }

    // Como queda un DNI despues de consultarlo.
    public enum ResultadoIdentidad { Verificada, NoEncontrada, Fallecido, SinServicio }
}
