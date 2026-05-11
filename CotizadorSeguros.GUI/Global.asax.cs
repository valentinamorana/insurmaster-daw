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
            SeedData.Inicializar();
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
