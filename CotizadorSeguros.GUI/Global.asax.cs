using System;
using System.Web;
using System.Web.Optimization;
using CotizadorSeguros.BO;
using CotizadorSeguros.GUI.App_Start;

namespace CotizadorSeguros.GUI
{
    public partial class Global : HttpApplication
    {
        protected void Application_Start()
        {
            // La BO no lee la sesion web: pregunta "quien opera" a ContextoUsuario, y
            // la GUI le da la implementacion que lee SesionSeguridad / el request.
            // Va primero, antes de cualquier llamada a la BO.
            ContextoUsuario.Configurar(new ContextoUsuarioWeb());
            // Padron (RENAPER simulado) por SOAP; la URL sale de la configuracion.
            CotizadorSeguros.BO.Identidad.ServicioIdentidad.Configurar(new ServicioIdentidadSoap());

            BundleConfig.RegisterBundles(BundleTable.Bundles);
            try { DatosSemilla.Inicializar(); }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Application_Start] DatosSemilla fallo, BD no disponible al boot: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                // Ej.: la migracion de cifrado no pudo descifrar un dato legado. La app
                // arranca igual; la verificacion de integridad de abajo la deja en
                // mantenimiento hasta que se corrija el dato.
                System.Diagnostics.Trace.TraceError("[Application_Start] Inicializacion incompleta: " + ex);
            }
            catch (Exception ex)
            {
                // Un dato que no se puede leer: si la excepcion sale de aca, ASP.NET
                // responde 500 a todos los pedidos. La verificacion de abajo lo informa.
                System.Diagnostics.Trace.TraceError("[Application_Start] Inicializacion interrumpida: " + ex);
            }

#if DEBUG
            // SOLO DESARROLLO (en Release no se compila): actividad de demo de julio a
            // diciembre de 2026 para el dashboard. Una sola vez: al terminar bien deja
            // DatosDemoHistoricos = "1" en Configuracion. Si falla, la app arranca igual
            // y la verificacion de abajo informa lo que haya quedado mal.
            try
            {
                if (!DatosDemoHistoricos.YaCargados()) DatosDemoHistoricos.Cargar();
                DatosDemoHistoricos.AsegurarSiniestroRechazado();
                DatosDemoHistoricos.AsegurarPolizaEnMora();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Application_Start] Datos de demo historicos no cargados: " + ex);
            }
#endif

            // Verificar no lanza: lo que no puede leer lo informa como NoVerificada.
            var diferencias = VerificadorIntegridad.Verificar();
            if (diferencias.Count > 0)
            {
                var detalle = string.Join("; ", diferencias);
                System.Diagnostics.Trace.TraceError("[Application_Start] DVV NO COINCIDE: " + detalle);
                try
                {
                    BO_Bitacora.Log(
                        CotizadorSeguros.Entity.TipoEventoBitacora.Sistema,
                        "Integridad",
                        "Inconsistencia de DVV detectada al boot: " + detalle,
                        CotizadorSeguros.Entity.SeveridadBitacora.Critical);
                }
                catch { /* bitacora puede no estar disponible */ }
            }

            // Backup cada 24 h aunque nadie inicie sesion (ver BackupProgramado).
            BackupProgramado.Iniciar();
            // Control de mora una vez por dia (ver MoraProgramada).
            MoraProgramada.Iniciar();
        }

        protected void Application_End()
        {
            BackupProgramado.Detener();
            MoraProgramada.Detener();
        }

        protected void Session_Start()
        {
        }

        // A-16: el padron simulado (RenaperService.asmx, tambien su WSDL y su pagina de
        // ayuda) solo atiende a la propia app, que lo consulta por localhost. Los pedidos
        // que llegan por el tunel de Cloudflare o desde otra maquina reciben 403: el
        // servicio responde sin sesion ni limite de pedidos.
        protected void Application_BeginRequest()
        {
            var ruta = Request.AppRelativeCurrentExecutionFilePath;
            if (string.Equals(ruta, "~/RenaperService.asmx", StringComparison.OrdinalIgnoreCase)
                && !ContextoUsuarioWeb.EsLocal(Request))
            {
                Response.StatusCode = 403;
                Response.SuppressContent = true;
                CompleteRequest();
            }
        }

        protected void Application_AuthenticateRequest()
        {
        }

        // Lockdown de mantenimiento: si la integridad esta comprometida, ningun usuario
        // logueado puede navegar el sistema. Todo se redirige a Mantenimiento.aspx, donde
        // lo unico accionable (y solo para el webmaster) es restaurar o recalcular. Se
        // corre en PostAcquireRequestState porque ahi ya esta disponible la Session.
        protected void Application_PostAcquireRequestState()
        {
            var ctx = HttpContext.Current;
            if (ctx == null || ctx.Session == null) return;
            if (!SesionSeguridad.HaySesion) return;                 // anonimo: lo maneja Login/PaginaSegura

            // Las sesiones abiertas tambien verifican (el resultado se reutiliza 60 s y
            // se refresca en segundo plano, ver VerificarEnSegundoPlanoSiVencida):
            // sin esto, un cambio por SQL solo se detectaba en el proximo login.
            var pagina = ctx.Request.AppRelativeCurrentExecutionFilePath; // ej. "~/Default.aspx"
            if (string.IsNullOrEmpty(pagina) ||
                !pagina.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase)) return;
            try { VerificadorIntegridad.VerificarEnSegundoPlanoSiVencida(); }
            catch (System.Data.SqlClient.SqlException) { /* base caida: lo maneja la pagina */ }
            if (!VerificadorIntegridad.Comprometido) return;
            if (EsPaginaPermitidaEnMantenimiento(pagina)) return;

            ctx.Response.Redirect("~/Mantenimiento.aspx", false);
            ctx.ApplicationInstance.CompleteRequest();
        }

        private static bool EsPaginaPermitidaEnMantenimiento(string appRelativePath)
        {
            var p = appRelativePath.ToLowerInvariant();
            // logout.aspx ya no cierra sesion (es un postback de Mantenimiento), pero
            // se deja pasar: solo redirige.
            // CambiarClave.aspx, solo con el cambio obligatorio pendiente (A-01): si no, un
            // webmaster con la contrasena inicial no tendria salida.
            return p.EndsWith("/mantenimiento.aspx")
                || p.EndsWith("/login.aspx")
                || p.EndsWith("/logout.aspx")
                || (p.EndsWith("/cambiarclave.aspx") && SesionSeguridad.DebeCambiarClave);
        }

        protected void Application_Error()
        {
            var ex = Server.GetLastError();
            if (ex == null) return;

            // Una .aspx que no existe no es un error del sistema: no va a la bitacora
            // como Critical. Se deja el 404 para que IIS muestre NoEncontrado.aspx.
            var http = ex as HttpException;
            if (http != null && http.GetHttpCode() == 404)
            {
                Server.ClearError();
                Response.Clear();
                Response.StatusCode = 404;
                return;
            }

            // HTML en un campo (o en la URL) y archivos que superan el maximo: son datos
            // mal cargados, no fallas del sistema. Se explica que corregir y no van a la
            // bitacora como Critical. Redirect y no Transfer: el request rechazado se
            // volvia a validar dentro de ErrorPage y salia la pantalla cruda de ASP.NET.
            // Llegan envueltas en otras excepciones, por eso se recorre la cadena.
            bool archivoGrande = false, htmlEnDatos = false;
            for (var actual = ex; actual != null; actual = actual.InnerException)
            {
                if (actual is HttpRequestValidationException) htmlEnDatos = true;
                if (actual is HttpException h && h.WebEventCode == System.Web.Management.WebEventCodes.RuntimeErrorPostTooLarge) archivoGrande = true;
            }
            if (archivoGrande || htmlEnDatos)
            {
                Server.ClearError();
                SujetoIdioma.Reiniciar();
                Response.Redirect("~/ErrorPage.aspx?e=" + (archivoGrande ? "archivo" : "caracteres"), false);
                CompleteRequest();
                return;
            }

            var root = ex;
            while (root.InnerException != null) root = root.InnerException;

            // Escritura rechazada porque la tabla fue alterada por fuera: no es una falla
            // del sistema. Queda en la bitacora y el proximo pedido verifica y pasa a
            // mantenimiento (ver VerificadorIntegridad.FueRechazoPorIntegridad).
            if (VerificadorIntegridad.FueRechazoPorIntegridad(ex))
            {
                Server.ClearError();
                SujetoIdioma.Reiniciar();
                Response.Redirect("~/Mantenimiento.aspx", false);
                CompleteRequest();
                return;
            }

            // Un postback alterado (combo con un valor que no estaba, ViewState tocado)
            // es un dato invalido del navegador, no una falla del sistema.
            var manipulado = root is System.Web.UI.ViewStateException
                || (root is ArgumentException && (root.StackTrace ?? "").Contains("ValidateEvent"));
            for (var actual = ex; actual != null && !manipulado; actual = actual.InnerException)
                if (actual is System.Web.UI.ViewStateException) manipulado = true;

            // El detalle tecnico (tipo, mensaje, stack) queda SOLO del lado servidor:
            // exponerlo al usuario filtra internals (SQL, rutas, connection string) y,
            // si el mensaje contiene input, habilita XSS reflejado en ErrorPage.
            System.Diagnostics.Trace.TraceError(
                "[Application_Error] " + root.GetType().FullName + ": " + root.Message + "\n" + root.StackTrace);
            try
            {
                var evento = BO_Bitacora.Log(
                    CotizadorSeguros.Entity.TipoEventoBitacora.Sistema,
                    "Error",
                    root.GetType().Name + ": " + root.Message,
                    manipulado ? CotizadorSeguros.Entity.SeveridadBitacora.Warning : CotizadorSeguros.Entity.SeveridadBitacora.Critical);
                // RF-06: un error no controlado (no un postback manipulado) abre una
                // incidencia; los repetidos en la hora se suman a la misma.
                if (!manipulado)
                    BO_Incidencia.RegistrarAutomatica(CotizadorSeguros.Entity.TipoIncidencia.Funcional, BO_Incidencia.FuenteError,
                        CotizadorSeguros.Entity.SeveridadBitacora.Error, "INCIDENCIA_TIT_ERROR",
                        root.GetType().Name + ": " + root.Message + " (" + Request.AppRelativeCurrentExecutionFilePath + ")", evento);
            }
            catch { /* la bitacora puede no estar disponible */ }

            // Ultimo error de la sesion: lo adjunta "Reportar un problema" (sin el stack).
            if (Context.Session != null)
                Context.Session[ReportarProblema.ClaveUltimoError] =
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + root.GetType().Name + " en " + Request.AppRelativeCurrentExecutionFilePath;

            // Al usuario, solo un mensaje generico (sin internals). Se guarda la
            // CLAVE y no el texto: ErrorPage la traduce al renderizar, asi respeta
            // un cambio de idioma hecho desde la propia pagina de error.
            Session["ErrorMessage"] = "ERROR_MSG_INESPERADO";
            // Mismo HttpContext: los observers registrados son los de la pagina que
            // fallo. ErrorPage arranca con un sujeto limpio.
            SujetoIdioma.Reiniciar();
            Server.Transfer("~/ErrorPage.aspx");
        }

        // Sesion de ASP.NET vencida por inactividad (InProc): su fila de SesionActiva
        // queda cerrada por vencimiento (M-06).
        protected void Session_End()
        {
            try { SesionSeguridad.AlVencer(Session); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[Session_End] " + ex.Message); }
        }

    }
}
