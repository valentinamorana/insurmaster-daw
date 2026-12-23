using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Aviso por correo cuando se abre una incidencia automatica Critica (M-03).
    //  - Un solo correo por incidencia, a los usuarios activos con WEBMASTER que tienen email.
    //    Un evento que se suma a una incidencia abierta no manda otro.
    //  - Solo numero, tipo, fecha y el link: ni datos personales, ni IP, ni el detalle (el
    //    correo sale del sistema sin cifrar).
    //  - Sale en segundo plano: un servidor de correo caido no demora el login ni la
    //    verificacion que abrio la incidencia. Si falla, queda en la bitacora.
    public static class AlertaIncidencia
    {
        public const string ClaveActivadas = "ALERTAS_CORREO";

        // Las pruebas lo hacen en el momento.
        internal static Action<Action> EnSegundoPlano = envio => Task.Run(envio);

        internal static void Avisar(Incidencia inc)
        {
            try
            {
                if (inc.Severidad != SeveridadBitacora.Critical || BO_Configuracion.Entero(ClaveActivadas) == 0) return;
                var para = Destinatarios();
                if (para.Count == 0)
                {
                    BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Incidencia.Modulo,
                        $"Alerta de {inc.Numero} sin enviar: ningún webmaster activo tiene un email válido", SeveridadBitacora.Warning);
                    return;
                }
                // El texto se arma aca: el hilo del envio no tiene el idioma del pedido. La fecha,
                // en formato fijo: el regional seria el de quien disparo el evento.
                var tipo = SujetoIdioma.Actual.TraducirCodigo("TIPOINCIDENCIA_", inc.Tipo.ToString());
                var url = ServicioCorreo.UrlPublica;
                var mensaje = new MensajeCorreo
                {
                    Para = string.Join(",", para),
                    Asunto = Textos.T("ALERTA_CORREO_ASUNTO", inc.Numero),
                    Cuerpo = Textos.T("ALERTA_CORREO_CUERPO", inc.Numero, tipo, inc.FechaDeteccion.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture),
                        url == null ? Textos.T("ALERTA_CORREO_SIN_LINK") : url + "/Incidencias.aspx?id=" + inc.Id)
                };
                var servicio = ServicioCorreo.Actual;
                EnSegundoPlano(() => Enviar(servicio, mensaje, inc.Numero, para.Count));
            }
            catch (Exception ex) { Fallo(inc.Numero, ex); }
        }

        private static void Enviar(IServicioCorreo servicio, MensajeCorreo mensaje, string numero, int destinatarios)
        {
            try
            {
                servicio.Enviar(mensaje);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Incidencia.Modulo,
                    $"Alerta de {numero} enviada por correo a {destinatarios} webmaster(s)", SeveridadBitacora.Info);
            }
            catch (Exception ex) { Fallo(numero, ex); }
        }

        // Solo el tipo de error: el mensaje puede traer datos del servidor de correo.
        private static void Fallo(string numero, Exception ex)
        {
            Trace.TraceError("AlertaIncidencia: " + ex);
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Incidencia.Modulo,
                $"No se pudo enviar la alerta de {numero} por correo ({ex.GetType().Name})", SeveridadBitacora.Error);
        }

        // Una direccion mal cargada no deja sin aviso a los demas.
        private static List<string> Destinatarios() =>
            new DAL_Usuario().Listar(cargarComponentes: true)
                .Where(u => u.Activo && u.TienePatente(BO_Configuracion.Patente))
                .Select(u => ServicioCorreo.DireccionValida(u.Email)).Where(e => e != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
