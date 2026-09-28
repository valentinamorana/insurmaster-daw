using System;

namespace CotizadorSeguros.Entity
{
    // Texto de una clave en un idioma. La clave es la "etiqueta" que llevan los
    // controles de las pantallas (data-i18n) y es unica por idioma. Modulo solo
    // agrupa para el ABM.
    public class Traduccion
    {
        // Sufijo con el que se copian las traducciones al crear un idioma nuevo:
        // marca que el texto todavia esta en el idioma de origen.
        public const string MarcaPendiente = "*";

        public int Id { get; set; }
        public int IdiomaId { get; set; }
        public string Clave { get; set; }
        public string Texto { get; set; }
        public string Modulo { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime? FechaModificacion { get; set; }
        public int? CreadoPor { get; set; }
        public int? ModificadoPor { get; set; }

        public bool Pendiente => Texto != null && Texto.EndsWith(MarcaPendiente);

        public Traduccion() { }

        public Traduccion(int idiomaId, string clave, string texto, string modulo = null)
        {
            IdiomaId = idiomaId;
            Clave = clave;
            Texto = texto;
            Modulo = modulo;
        }

        public override string ToString() => $"{Clave}: {Texto}";
    }
}
