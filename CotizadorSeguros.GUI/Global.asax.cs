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
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            try { SeedData.Inicializar(); }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("[Application_Start] SeedData fallo, BD no disponible al boot: " + ex.Message);
            }
            CacheCatalogos.Refrescar();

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
        }

        protected void Session_Start()
        {
        }

        protected void Application_BeginRequest()
        {
        }

        protected void Application_AuthenticateRequest()
        {
        }

        protected void Application_Error()
        {
            var ex = Server.GetLastError();
            if (ex != null)
            {
                var root = ex;
                while (root.InnerException != null) root = root.InnerException;
                Session["ErrorMessage"] = root.GetType().FullName + ": " + root.Message + "\n\n" + root.StackTrace;
                Server.Transfer("~/ErrorPage.aspx");
            }
        }

        protected void Session_End()
        {
        }

        protected void Application_End()
        {
        }
    }
}
