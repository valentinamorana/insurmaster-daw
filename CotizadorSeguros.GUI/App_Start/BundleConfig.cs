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
                      "~/Scripts/fechas.js"));

            bundles.Add(new Bundle("~/Content/css").Include(
                      "~/Content/bootstrap.min.css",
                      "~/Content/Site.css"));
        }
    }
}
