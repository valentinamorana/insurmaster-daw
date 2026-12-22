using System.Collections.Generic;

namespace CotizadorSeguros.BO.Ajax
{
    // Asistente de ayuda (RF-04), detras de Chatbot.ashx. Devuelve solo textos
    // fijos del asistente: nunca datos de clientes, polizas ni usuarios. Las
    // respuestas (tambien las de error) tienen la forma {tipo, texto, sugerencias}
    // que espera Scripts/chatbot.js.
    public sealed class EndpointChatbot : EndpointAjax
    {
        protected override string Patente => null;
        protected override string ClaveLimite => "ChatbotEnvios";
        public override int MaxPorMinuto => BO_Chatbot.MaxMensajesPorMinuto;

        protected override string TextoErrorGeneral() => Textos.T("CHATBOT_ERR_GENERAL");
        protected override string TextoErrorSesion() => Textos.T("CHATBOT_ERR_SESION");
        protected override string TextoErrorLimite() => Textos.T("CHATBOT_ERR_LIMITE");

        protected override Dictionary<string, object> CuerpoError(string texto) =>
            new Dictionary<string, object> { { "tipo", "Error" }, { "texto", texto }, { "sugerencias", new string[0] } };

        protected override RespuestaAjax Atender(PedidoAjax p)
        {
            var bo = new BO_Chatbot();
            // Saludo al abrir la ventana: no cuenta para el limite.
            if (p.Dato("accion") == "inicio")
            {
                return Ok(new Dictionary<string, object>
                {
                    { "tipo", "Bienvenida" },
                    { "texto", Textos.T("CHATBOT_BIENVENIDA") },
                    { "sugerencias", bo.Sugerencias(p.TienePatente) }
                });
            }

            // El mensaje solo se compara contra palabras clave y nunca se devuelve
            // ni se muestra.
            var mensaje = p.Dato("mensaje");
            if (string.IsNullOrWhiteSpace(mensaje)) return Error(400, Textos.T("CHATBOT_ERR_VACIO"));
            if (!BO_Chatbot.MensajeValido(mensaje)) return Error(400, Textos.T("CHATBOT_ERR_LARGO", BO_Chatbot.MaxLargoMensaje));
            if (!Permitir(p)) return ErrorLimite();

            var r = bo.Responder(mensaje, p.TienePatente);
            return Ok(new Dictionary<string, object>
            {
                { "tipo", r.Tipo.ToString() },
                { "texto", r.Texto },
                { "sugerencias", r.Sugerencias }
            });
        }
    }
}
