using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Endpoint del asistente de ayuda (RF-04). Lo llama Scripts/chatbot.js con
    // fetch (POST, JSON). Controla:
    //  - sesion vigente (la misma que las paginas: SesionSeguridad.HaySesion);
    //  - pedido del propio sitio (POST con X-Requested-With; la cookie de sesion
    //    ademas es SameSite=Lax);
    //  - largo del mensaje y hasta 20 mensajes por minuto por sesion.
    // Devuelve solo textos fijos del asistente: nunca datos de clientes, polizas
    // ni usuarios. El navegador los muestra con textContent (nunca como HTML).
    public class ChatbotHandler : IHttpHandler, IRequiresSessionState
    {
        private const string ClaveEnvios = "ChatbotEnvios";
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public bool IsReusable => true;

        public void ProcessRequest(HttpContext context)
        {
            var res = context.Response;
            res.ContentType = "application/json";
            res.Cache.SetCacheability(HttpCacheability.NoCache);
            res.Cache.SetNoStore();
            res.AddHeader("X-Content-Type-Options", "nosniff");

            var req = context.Request;
            if (req.HttpMethod != "POST" || req.Headers["X-Requested-With"] != "XMLHttpRequest")
            {
                Responder(res, 400, Error("CHATBOT_ERR_GENERAL"));
                return;
            }
            if (!SesionSeguridad.HaySesion)
            {
                Responder(res, 401, Error("CHATBOT_ERR_SESION"));
                return;
            }

            try
            {
                var bo = new BO_Chatbot();
                // Saludo al abrir la ventana: no cuenta para el limite.
                // Sin validacion de ASP.NET: el mensaje solo se compara contra palabras clave
                // y nunca se devuelve ni se muestra (un "<" no tiene por que dar error).
                var form = req.Unvalidated.Form;
                if (form["accion"] == "inicio")
                {
                    Responder(res, 200, new Dictionary<string, object>
                    {
                        { "tipo", "Bienvenida" },
                        { "texto", T("CHATBOT_BIENVENIDA") },
                        { "sugerencias", bo.Sugerencias(SesionSeguridad.TienePatente) }
                    });
                    return;
                }

                var mensaje = form["mensaje"];
                if (string.IsNullOrWhiteSpace(mensaje)) { Responder(res, 400, Error("CHATBOT_ERR_VACIO")); return; }
                if (!BO_Chatbot.MensajeValido(mensaje))
                {
                    Responder(res, 400, Error("CHATBOT_ERR_LARGO", BO_Chatbot.MaxLargoMensaje));
                    return;
                }
                if (!Permitir(context.Session))
                {
                    Responder(res, 429, Error("CHATBOT_ERR_LIMITE"));
                    return;
                }

                var r = bo.Responder(mensaje, SesionSeguridad.TienePatente);
                Responder(res, 200, new Dictionary<string, object>
                {
                    { "tipo", r.Tipo.ToString() },
                    { "texto", r.Texto },
                    { "sugerencias", r.Sugerencias }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Chatbot] " + ex);
                Responder(res, 500, Error("CHATBOT_ERR_GENERAL"));
            }
        }

        // Limite por sesion: los momentos de los ultimos mensajes viven en la sesion.
        private static bool Permitir(HttpSessionState sesion)
        {
            var enviados = sesion[ClaveEnvios] as List<DateTime>;
            if (enviados == null) sesion[ClaveEnvios] = enviados = new List<DateTime>();
            lock (enviados) return BO_Chatbot.PermitirMensaje(enviados, DateTime.Now);
        }

        private static string T(string clave, params object[] args) => SujetoIdioma.Actual.Traducir(clave, args);

        private static Dictionary<string, object> Error(string clave, params object[] args) =>
            new Dictionary<string, object> { { "tipo", "Error" }, { "texto", T(clave, args) }, { "sugerencias", new string[0] } };

        private static void Responder(HttpResponse res, int estado, object cuerpo)
        {
            res.StatusCode = estado;
            res.TrySkipIisCustomErrors = true;
            res.Write(Json.Serialize(cuerpo));
        }
    }
}
