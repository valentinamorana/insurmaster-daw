using System.Web.Optimization;

namespace CotizadorSeguros.GUI.App_Start
{
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            // Use Bundle (no JsMinify) instead of ScriptBundle: bootstrap.bundle.min.js
            // ships pre-minified ES6+, and the legacy Microsoft.Ajax.Utilities minifier
            // crashes on modern syntax.
            bundles.Add(new Bundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.bundle.min.js",
                      "~/Scripts/fechas.js",
                      "~/Scripts/chatbot.js",
                      "~/Scripts/confirmacion.js",
                      "~/Scripts/renaper.js",
                      "~/Scripts/vehiculos-cliente.js"));
        }
    }
}
