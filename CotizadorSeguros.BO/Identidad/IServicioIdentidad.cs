using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Identidad
{
    // Servicio de identidad (padron). La BO no sabe como se consulta: la GUI registra
    // la implementacion que llama al servicio SOAP (ServicioIdentidadSoap), las
    // pruebas usan el padron simulado en memoria. Ninguna implementacion se conecta
    // al RENAPER real.
    public interface IServicioIdentidad
    {
        // Lanza una excepcion si el servicio no responde (eso es "sin servicio",
        // distinto de "no encontrado").
        PersonaIdentidad ConsultarPersona(string dni);
    }
}
