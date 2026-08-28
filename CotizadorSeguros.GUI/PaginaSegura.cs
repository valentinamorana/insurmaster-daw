using System;
using System.Linq;
using System.Web;
using System.Web.UI;

namespace CotizadorSeguros.GUI
{
    public abstract class PaginaSegura : Page
    {
        // Patentes que habilitan esta pagina. Alcanza con tener una.
        protected abstract string[] PatentesRequeridas { get; }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);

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

        // Confirmacion de baja que nombra el registro. Un cartel generico ("Dar de
        // baja?") no protege de nada: dice lo mismo en todas las filas, asi que el
        // que se equivoco de fila lo acepta igual.
        //
        // El identificador puede traer comillas o acentos, y termina dentro de un
        // literal de JavaScript: JavaScriptStringEncode lo escapa. El HtmlEncode
        // del atributo lo hace WebForms al renderizar.
        protected static string ConfirmarBaja(object identificador)
        {
            var nombre = (identificador ?? "").ToString().Trim();
            var texto = nombre.Length == 0
                ? "¿Dar de baja este registro?"
                : "¿Dar de baja " + nombre + "?";
            return "return confirm('" + HttpUtility.JavaScriptStringEncode(texto) + "');";
        }

        // Deja un modal de Bootstrap abierto despues del postback. Se usa cuando el
        // servidor rechaza el formulario: el dialogo tiene que volver con los datos
        // que el usuario cargo y el motivo del rechazo, no cerrarse y perderlo todo.
        //
        // Va dentro de un listener de 'load' porque el bundle de Bootstrap se
        // renderiza al final del body, despues del <form>: en el momento en que
        // este script se inserta, bootstrap.Modal todavia no existe.
        // limpiarValidacion en false SOLO cuando el dialogo se reabre porque la
        // validacion fallo: ahi los mensajes son el motivo por el que volvio.
        protected void AbrirModal(string idModal, bool limpiarValidacion = true)
        {
            // Los validators guardan su estado en el ViewState. Un intento fallido
            // los deja marcados como invalidos, y a partir de ahi CUALQUIER postback
            // los vuelve a pintar: abris "Nuevo" con el formulario vacio y ya te
            // recibe con "Ingresa un codigo" sin haber enviado nada. Antes de
            // mostrar el dialogo en limpio hay que apagar los que viven adentro.
            var limpiar = limpiarValidacion
                ? "  if (window.Page_Validators) {" +
                  "    for (var i = 0; i < Page_Validators.length; i++) {" +
                  "      var v = Page_Validators[i];" +
                  "      if (d.contains(v)) {" +
                  "        v.isvalid = true;" +
                  "        if (typeof ValidatorUpdateDisplay === 'function') { ValidatorUpdateDisplay(v); }" +
                  "      }" +
                  "    }" +
                  "  }"
                : "";

            var script =
                "window.addEventListener('load', function () {" +
                "  var d = document.getElementById('" + idModal + "');" +
                "  if (!d) { return; }" +
                limpiar +
                // El foco va al primer campo editable apenas abre, para poder
                // escribir sin tener que ir al mouse.
                "  d.addEventListener('shown.bs.modal', function () {" +
                "    var c = d.querySelector('input:not([type=hidden]):not([disabled]), textarea, select');" +
                "    if (c) { c.focus(); if (c.select) { c.select(); } }" +
                "  }, { once: true });" +
                // getOrCreateInstance y no new: cada new deja su propia instancia
                // enganchada al mismo div, y con ella un backdrop que ya no se limpia.
                "  bootstrap.Modal.getOrCreateInstance(d).show();" +
                "});";
            ClientScript.RegisterStartupScript(GetType(), "abrir_" + idModal, script, true);
        }
    }
}
