using System;
using System.Web.Services;
using CotizadorSeguros.BO.Identidad;

namespace CotizadorSeguros.GUI
{
    // Servicio SOAP del padron simulado (el "RENAPER" de prueba). Solo expone
    // PadronSimulado (BO): las reglas del padron no viven aca. El contrato
    // (PersonaRenaper) no cambio, asi que el proxy ServiceReference1 sigue sirviendo.
    // Solo responde a pedidos locales (A-16): ver Global.asax, Application_BeginRequest.
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class RenaperService : System.Web.Services.WebService
    {
        [WebMethod(Description = "Devuelve los datos de identidad asociados a un número de documento.")]
        public PersonaRenaper ConsultarPersona(string dni)
        {
            var p = PadronSimulado.Buscar(dni);
            return new PersonaRenaper
            {
                Encontrada = p.Encontrada,
                Dni = p.Dni,
                Nombre = p.Nombre,
                Apellido = p.Apellido,
                FechaNacimiento = p.FechaNacimiento,
                Sexo = p.Sexo,
                Nacionalidad = p.Nacionalidad,
                Fallecido = p.Fallecido,
                Mensaje = p.Mensaje
            };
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
}
