using System.Collections.Generic;
using System.Xml.Serialization;

namespace CotizadorSeguros.BO
{
    // Formato de intercambio XML de clientes (texto plano, sin cifrar).
    // Todo es string a proposito: un elemento ausente deserializa como null y
    // eso permite rechazar archivos con campos faltantes en vez de asumir defaults.
    [XmlRoot("Clientes")]
    public class ClientesXml
    {
        [XmlElement("Cliente")]
        public List<ClienteXml> Items { get; set; } = new List<ClienteXml>();
    }

    public class ClienteXml
    {
        public string Dni { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string FechaNacimiento { get; set; }
        public string Email { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
        public string CodigoPostal { get; set; }
        public string AntecedentesNegativos { get; set; }
        public string CantidadSiniestros { get; set; }
        public string Validado { get; set; }
        public string RequiereAprobacionEspecial { get; set; }
    }
}
