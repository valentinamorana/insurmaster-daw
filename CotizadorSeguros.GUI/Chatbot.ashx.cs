using CotizadorSeguros.BO.Ajax;

namespace CotizadorSeguros.GUI
{
    // Endpoint del asistente de ayuda (RF-04). Lo llama Scripts/chatbot.js con
    // fetch (POST). Los controles (POST del propio sitio, sesion, largo del mensaje
    // y hasta 20 mensajes por minuto por sesion) son los de ManejadorAjax /
    // EndpointAjax, comunes a los tres endpoints AJAX; la logica esta en
    // EndpointChatbot (BO).
    public class ChatbotHandler : ManejadorAjax
    {
        protected override EndpointAjax CrearEndpoint() => new EndpointChatbot();
    }
}
