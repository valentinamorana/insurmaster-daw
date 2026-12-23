using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using CotizadorSeguros.BO;
using CotizadorSeguros.BO.Ajax;

namespace CotizadorSeguros.GUI
{
    // Base de los endpoints AJAX (Chatbot.ashx, Renaper.ashx, VehiculosCliente.ashx).
    // Solo traduce entre HTTP y la BO: arma el PedidoAjax con el request y la sesion,
    // y escribe la RespuestaAjax como JSON. Los controles (POST del propio sitio,
    // sesion, patente, limite por minuto) estan en EndpointAjax (BO), una sola vez
    // para los tres, y se prueban sin servidor web.
    //
    // El navegador muestra lo que vuelve con textContent o value, nunca como HTML.
    public abstract class ManejadorAjax : IHttpHandler, IRequiresSessionState
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public bool IsReusable => true;

        protected abstract EndpointAjax CrearEndpoint();

        public void ProcessRequest(HttpContext context)
        {
            var res = context.Response;
            res.ContentType = "application/json";
            res.Cache.SetCacheability(HttpCacheability.NoCache);
            res.Cache.SetNoStore();
            res.AddHeader("X-Content-Type-Options", "nosniff");

            // Fechas y textos en el idioma de la sesion, como en las paginas.
            var idioma = SujetoIdioma.Actual.IdiomaActual;
            System.Threading.Thread.CurrentThread.CurrentCulture = Formato.CulturaDe(idioma?.Codigo);

            var req = context.Request;
            var sesion = context.Session;
            var pedido = new PedidoAjax
            {
                Metodo = req.HttpMethod,
                EsXhr = req.Headers["X-Requested-With"] == "XMLHttpRequest",
                SitioFetch = req.Headers["Sec-Fetch-Site"],
                HaySesion = SesionSeguridad.HaySesion,
                DebeCambiarClave = SesionSeguridad.DebeCambiarClave,
                TienePatente = SesionSeguridad.TienePatente,
                // Sin la validacion de ASP.NET (un "<" en el chatbot no tiene por que
                // dar error): cada endpoint valida sus datos.
                Formulario = req.HttpMethod == "POST" ? req.Unvalidated.Form : new System.Collections.Specialized.NameValueCollection(),
                Envios = clave => Registro(sesion, clave),
                Ahora = DateTime.Now
            };

            RespuestaAjax respuesta;
            try
            {
                respuesta = CrearEndpoint().Procesar(pedido);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[" + GetType().Name + "] " + ex);
                respuesta = new RespuestaAjax(500, new Dictionary<string, object> { { "error", true } });
            }

            res.StatusCode = respuesta.Estado;
            res.TrySkipIisCustomErrors = true;
            res.Write(Json.Serialize(respuesta.Cuerpo));
        }

        // Los momentos de los ultimos pedidos viven en la sesion (uno por endpoint).
        private static List<DateTime> Registro(HttpSessionState sesion, string clave)
        {
            if (sesion == null) return null;
            var lista = sesion[clave] as List<DateTime>;
            if (lista == null) sesion[clave] = lista = new List<DateTime>();
            return lista;
        }
    }
}
