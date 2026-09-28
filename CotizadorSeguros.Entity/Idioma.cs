using System;

namespace CotizadorSeguros.Entity
{
    // Idioma disponible en el sistema. EsDefecto marca el idioma con el que
    // arranca una sesion nueva; el idioma en uso de cada usuario vive en su
    // sesion, no aca.
    public class Idioma : IAuditable
    {
        public int Id { get; set; }
        public string Codigo { get; set; }      // 'es', 'en', 'pt-br'
        public string Nombre { get; set; }      // 'Espanol', 'English'
        public bool EsDefecto { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }
        public bool Activo { get; set; } = true;

        public Idioma() { }

        public Idioma(string codigo, string nombre)
        {
            Codigo = codigo;
            Nombre = nombre;
        }

        public override string ToString() => Nombre;
    }
}
