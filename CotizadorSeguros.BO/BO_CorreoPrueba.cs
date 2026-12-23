using System;
using System.Diagnostics;
using System.Globalization;
using System.Net.Mail;
using CotizadorSeguros.BO.Correo;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Correo de prueba (M-07): el webmaster comprueba que el servidor de correo anda. Va solo
    // a su propio email. El motivo de una falla se explica con textos propios: el mensaje del
    // servidor puede traer el host, el usuario u otros datos internos.
    public static class BO_CorreoPrueba
    {
        // Devuelve el mensaje de resultado; si falla, ExcepcionNegocio con el motivo.
        public static string Enviar()
        {
            BO_Usuario.ExigirWebmasterConfiable("envío de un correo de prueba");
            var actor = new DAL_Usuario().ObtenerPorId(Auditoria.UsuarioActual() ?? 0);
            var para = ServicioCorreo.DireccionValida(actor?.Email);
            if (para == null) throw new ExcepcionNegocio(Textos.T("CORREOPRUEBA_ERR_SIN_EMAIL"));

            var servicio = ServicioCorreo.Actual;
            try
            {
                servicio.Enviar(new MensajeCorreo
                {
                    Para = para,
                    Asunto = Textos.T("CORREOPRUEBA_ASUNTO"),
                    Cuerpo = Textos.T("CORREOPRUEBA_CUERPO", DateTime.Now.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture))
                });
            }
            catch (Exception ex)
            {
                var motivo = Motivo(ex);
                Trace.TraceError("BO_CorreoPrueba: " + ex);
                BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Configuracion.Modulo,
                    $"Correo de prueba: no se pudo enviar ({motivo}, {ex.GetType().Name})", SeveridadBitacora.Error);
                throw new ExcepcionNegocio(Textos.T("CORREOPRUEBA_ERR_" + motivo));
            }
            var carpeta = servicio is ServicioCorreoCarpeta;
            BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Configuracion.Modulo,
                carpeta ? "Correo de prueba guardado como .eml (modo Carpeta)" : "Correo de prueba enviado", SeveridadBitacora.Info);
            return carpeta ? Textos.T("CORREOPRUEBA_MSG_CARPETA") : Textos.T("CORREOPRUEBA_MSG_ENVIADO", para);
        }

        internal static string Motivo(Exception ex)
        {
            if (ex is ConfiguracionCorreoException) return "CONFIGURACION";
            if (ex is SmtpFailedRecipientException) return "DESTINATARIO";
            if (ex is SmtpException smtp)
            {
                // 530, 534 y 535: el servidor pide autenticarse o rechazo el usuario o la clave.
                var codigo = (int)smtp.StatusCode;
                if (codigo == 530 || codigo == 534 || codigo == 535) return "CREDENCIALES";
                // Sin respuesta SMTP: no se pudo conectar, no contesto a tiempo o fallo el SSL.
                if (smtp.StatusCode == SmtpStatusCode.GeneralFailure) return "CONEXION";
            }
            return "ENVIO";
        }
    }
}
