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

        // Filtros de los listados: el termino de busqueda tiene que aparecer en alguno
        // de los campos (sin distinguir mayusculas). Termino vacio = sin filtro.
        protected static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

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
