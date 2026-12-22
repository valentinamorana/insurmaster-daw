using System.Collections.Generic;

namespace CotizadorSeguros.Entity
{
    // Respuesta del asistente de ayuda (RF-04). Pregunta y Respuesta son CLAVES de
    // traduccion (el texto esta en cada idioma); PalabrasClave son palabras sueltas,
    // en cualquier idioma, separadas por coma. Sin patente, la ve cualquier usuario.
    public class ChatbotRespuesta
    {
        public int Id { get; set; }
        public string PalabrasClave { get; set; }
        public string Pregunta { get; set; }
        public string Respuesta { get; set; }
        public string PatenteRequerida { get; set; }
        public bool Activo { get; set; } = true;
    }

    public enum TipoRespuestaChatbot
    {
        Respuesta,       // se encontro una respuesta y el usuario la puede ver
        SinPermiso,      // la mejor respuesta pide una patente que el rol no tiene
        NoEntendida      // ninguna respuesta alcanza el puntaje minimo
    }

    // Lo que el asistente contesta: solo textos fijos, nunca datos del sistema.
    public class RespuestaChatbot
    {
        public TipoRespuestaChatbot Tipo { get; set; }
        public string Texto { get; set; }
        public List<string> Sugerencias { get; set; } = new List<string>();
        public int? RespuestaId { get; set; }
    }

    // Textos de una respuesta en un idioma (pantalla de administracion).
    public class TextoChatbot
    {
        public string Pregunta { get; set; }
        public string Respuesta { get; set; }
    }
}
