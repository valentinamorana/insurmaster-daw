using System;
using System.Collections.Generic;
using System.Diagnostics;
using CotizadorSeguros.DAL;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.BO
{
    // Registro y consulta de los intentos de inicio de sesion (RF-02).
    public class BO_IntentoLogin
    {
        private static readonly DAL_IntentoLogin _dal = new DAL_IntentoLogin();

        // Lo llama BO_Usuario.IniciarSesion en cada rama. Igual que la bitacora, no
        // corta el login si falla: un error al registrar no puede dejar a nadie afuera
        // (ni adentro). Devuelve el Id del intento, o null si no se pudo registrar.
        internal static int? Registrar(string nombreIngresado, int? usuarioId, MotivoIntentoLogin motivo, int? numeroIntento = null)
        {
            try
            {
                var intento = new IntentoLogin
                {
                    Fecha = DetectorActividadSospechosa.Ahora(),
                    NombreIngresado = nombreIngresado,
                    UsuarioId = usuarioId,
                    Exitoso = motivo == MotivoIntentoLogin.Exitoso,
                    Motivo = motivo,
                    NumeroIntento = numeroIntento,
                    Ip = IpCliente.Normalizar(ContextoUsuario.IpCliente)
                };
                var id = _dal.Alta(intento);
                intento.Id = id;
                // RF-03: reglas de actividad sospechosa sobre el intento ya registrado.
                DetectorActividadSospechosa.TrasIntento(intento);
                return id;
            }
            catch (Exception ex)
            {
                Trace.TraceError("BO_IntentoLogin.Registrar fallo: " + ex);
                return null;
            }
        }

        // ---- Consulta (SeguridadUsuarios.aspx). La BO repite el control de la pagina. ----

        public const int MaxIntentosExportacion = 5000;

        public ResultadoIntentosLogin Listar(FiltroIntentoLogin filtro)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            ValidarRango(filtro);
            return _dal.Listar(filtro);
        }

        public List<TotalIntentosUsuario> TotalesPorUsuario(FiltroIntentoLogin filtro)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            ValidarRango(filtro);
            return _dal.TotalesPorUsuario(filtro);
        }

        // PDF con los intentos que cumplen el filtro (como mucho MaxIntentosExportacion,
        // los mas recientes) y los totales por usuario. Queda en la bitacora.
        public byte[] ExportarPdf(FiltroIntentoLogin filtro)
        {
            BO_Usuario.ExigirPatente(BO_Usuario.PatenteBloquearUsuario);
            if (filtro == null) filtro = new FiltroIntentoLogin();
            ValidarRango(filtro);
            var pagina = new FiltroIntentoLogin
            {
                UsuarioId = filtro.UsuarioId, Exitoso = filtro.Exitoso, Motivo = filtro.Motivo,
                Desde = filtro.Desde, Hasta = filtro.Hasta, Pagina = 1, TamanioPagina = MaxIntentosExportacion
            };
            var resultado = _dal.Listar(pagina);
            var totales = _dal.TotalesPorUsuario(filtro);

            var pdf = new Documentos.GeneradorPdfIntentos().Generar(resultado.Intentos, totales, filtro,
                resultado.Total, ContextoUsuario.NombreUsuario);

            BO_Bitacora.Log(TipoEventoBitacora.Sistema, BO_Usuario.ModuloSeguridad,
                $"Exportacion de intentos de login a PDF: {resultado.Intentos.Count} de {resultado.Total} intento(s)");
            return pdf;
        }

        private static void ValidarRango(FiltroIntentoLogin filtro)
        {
            if (filtro != null && filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Desde.Value >= filtro.Hasta.Value)
                throw new ExcepcionNegocio(Textos.T("ERR_SEGURIDAD_RANGO_FECHAS"));
        }
    }
}
