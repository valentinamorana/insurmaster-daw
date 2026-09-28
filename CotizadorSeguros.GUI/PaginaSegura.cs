using System;
using System.Linq;

namespace CotizadorSeguros.GUI
{
    // Pagina que exige sesion y al menos una de las patentes declaradas. La
    // traduccion (observer del idioma) la hereda de PaginaTraducible.
    public abstract class PaginaSegura : PaginaTraducible
    {
        // Patentes que habilitan esta pagina. Alcanza con tener una.
        protected abstract string[] PatentesRequeridas { get; }

        protected override void VerificarAcceso()
        {
            if (!SesionSeguridad.HaySesion)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            var requeridas = PatentesRequeridas;
            if (requeridas != null && requeridas.Length > 0 &&
                !requeridas.Any(SesionSeguridad.TienePatente))
            {
                Response.Redirect("Default.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);
    }
}
