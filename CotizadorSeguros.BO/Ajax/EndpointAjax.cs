using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO.Ajax
{
    // Pedido AJAX visto desde la BO, sin HttpContext: lo arma la GUI
    // (ManejadorAjax) con los datos del request y la sesion, y las pruebas lo
    // arman a mano. Asi los controles de los endpoints se prueban sin servidor web.
    public sealed class PedidoAjax
    {
        public string Metodo { get; set; }

        // Encabezado X-Requested-With: XMLHttpRequest. Un formulario de otro sitio
        // no puede mandarlo, y fetch desde otro origen necesitaria un preflight
        // CORS que el sitio no autoriza.
        public bool EsXhr { get; set; }

        // Encabezado Sec-Fetch-Site (lo pone el navegador, la pagina no lo puede
        // cambiar). Si viene, tiene que ser "same-origin". Los navegadores viejos
        // no lo mandan: ahi alcanza con X-Requested-With y la cookie SameSite.
        public string SitioFetch { get; set; }

        // Sesion vigente (SesionSeguridad.HaySesion en la GUI).
        public bool HaySesion { get; set; }

        // A-01: la sesion tiene pendiente el cambio de contrasena obligatorio.
        public bool DebeCambiarClave { get; set; }

        // Patentes de la sesion (control de la "pagina"; la BO repite el suyo).
        public Func<string, bool> TienePatente { get; set; }

        public NameValueCollection Formulario { get; set; } = new NameValueCollection();

        // Momentos de los ultimos pedidos de esta sesion, por clave de endpoint.
        public Func<string, List<DateTime>> Envios { get; set; }

        public DateTime Ahora { get; set; } = DateTime.Now;

        public string Dato(string nombre) => Formulario?[nombre];
    }

    public sealed class RespuestaAjax
    {
        public RespuestaAjax(int estado, Dictionary<string, object> cuerpo)
        {
            Estado = estado;
            Cuerpo = cuerpo ?? new Dictionary<string, object>();
        }

        public int Estado { get; }
        public Dictionary<string, object> Cuerpo { get; }
        public bool Ok => Estado == 200;
    }

    // Limite de pedidos por minuto (ventana deslizante). Lo usan los tres endpoints.
    public static class LimiteFrecuencia
    {
        public static bool Permitir(List<DateTime> enviados, DateTime ahora, int maximoPorMinuto)
        {
            if (enviados == null) throw new ArgumentNullException(nameof(enviados));
            lock (enviados)
            {
                enviados.RemoveAll(t => t <= ahora.AddMinutes(-1) || t > ahora);
                if (enviados.Count >= maximoPorMinuto) return false;
                enviados.Add(ahora);
                return true;
            }
        }
    }

    // Controles comunes de los endpoints AJAX (Chatbot.ashx, Renaper.ashx,
    // VehiculosCliente.ashx), en este orden:
    //  1. solo POST del propio sitio (X-Requested-With y, si viene, Sec-Fetch-Site);
    //  2. sesion vigente, sin el cambio de contrasena obligatorio pendiente (A-01, 403);
    //  3. integridad: con la base comprometida no se atiende nada (503), igual que las
    //     paginas, que Global.asax manda a Mantenimiento. Va antes de la patente
    //     porque lo alterado pueden ser justamente las patentes;
    //  4. patente de la "pagina" (la BO la vuelve a controlar con el usuario actual);
    //  5. lo propio de cada endpoint (validar datos, limite por minuto, consultar).
    // Los errores de negocio salen con su texto traducido; cualquier otro, con un
    // texto generico (el detalle va al trace, no al navegador).
    public abstract class EndpointAjax
    {
        // null: alcanza con tener sesion.
        protected abstract string Patente { get; }

        // Clave del registro de pedidos en la sesion (una por endpoint).
        protected abstract string ClaveLimite { get; }

        public abstract int MaxPorMinuto { get; }

        protected virtual string TextoErrorGeneral() => Textos.T("AJAX_ERR_GENERAL");
        protected virtual string TextoErrorSesion() => Textos.T("AJAX_ERR_SESION");
        protected virtual string TextoErrorLimite() => Textos.T("AJAX_ERR_LIMITE");
        protected virtual string TextoErrorMantenimiento() => Textos.T("AJAX_ERR_MANTENIMIENTO");

        public RespuestaAjax Procesar(PedidoAjax pedido)
        {
            if (pedido == null) throw new ArgumentNullException(nameof(pedido));
            if (!DelPropioSitio(pedido)) return Error(400, TextoErrorGeneral());
            if (!pedido.HaySesion) return Error(401, TextoErrorSesion());
            if (pedido.DebeCambiarClave) return Error(403, Textos.T("AJAX_ERR_CAMBIAR_CLAVE"));
            if (VerificadorIntegridad.Comprometido) return Error(503, TextoErrorMantenimiento());
            if (Patente != null && (pedido.TienePatente == null || !pedido.TienePatente(Patente)))
                return Error(403, Textos.T("ERR_SIN_PERMISO"));
            try
            {
                return Atender(pedido);
            }
            catch (ExcepcionNegocio ex)
            {
                // La BO repite el control de la patente: si lo rechaza ella, es un 403.
                var sinPermiso = ex.Message == Textos.T("ERR_SIN_PERMISO");
                return Error(sinPermiso ? 403 : 400, ex.Message);
            }
            catch (Exception ex)
            {
                Trace.TraceError("[" + GetType().Name + "] " + ex);
                VerificadorIntegridad.FueRechazoPorIntegridad(ex);
                return Error(500, TextoErrorGeneral());
            }
        }

        protected abstract RespuestaAjax Atender(PedidoAjax pedido);

        public static bool DelPropioSitio(PedidoAjax p) =>
            string.Equals(p.Metodo, "POST", StringComparison.OrdinalIgnoreCase)
            && p.EsXhr
            && (string.IsNullOrEmpty(p.SitioFetch) || string.Equals(p.SitioFetch, "same-origin", StringComparison.OrdinalIgnoreCase));

        // Cuenta el pedido para el limite por minuto de esta sesion.
        protected bool Permitir(PedidoAjax p)
        {
            var enviados = p.Envios?.Invoke(ClaveLimite);
            if (enviados == null) return false;   // sin registro no se puede limitar: se rechaza
            return LimiteFrecuencia.Permitir(enviados, p.Ahora, MaxPorMinuto);
        }

        protected RespuestaAjax ErrorLimite() => Error(429, TextoErrorLimite());

        protected virtual Dictionary<string, object> CuerpoError(string texto) =>
            new Dictionary<string, object> { { "error", true }, { "mensaje", texto } };

        protected RespuestaAjax Error(int estado, string texto) => new RespuestaAjax(estado, CuerpoError(texto));

        protected static RespuestaAjax Ok(Dictionary<string, object> cuerpo) => new RespuestaAjax(200, cuerpo);
    }
}
