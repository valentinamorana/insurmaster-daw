using System;
using System.Collections.Generic;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // El master tambien es observer del idioma: el menu, el selector y el pie
    // son HTML estatico con <%: T("...") %>, que se evalua al renderizar con el
    // idioma que recibio en OnNext.
    public partial class Site : System.Web.UI.MasterPage, IObserver<Idioma>
    {
        private IDisposable _suscripcion;

        protected Idioma IdiomaActual { get; private set; }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            var sujeto = SujetoIdioma.Actual;
            _suscripcion = sujeto.Subscribe(this);
            IdiomaActual = sujeto.IdiomaActual;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!SesionSeguridad.HaySesion)
            {
                Response.Redirect("Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
        }

        protected override void OnUnload(EventArgs e)
        {
            _suscripcion?.Dispose();
            base.OnUnload(e);
        }

        public void OnNext(Idioma value)
        {
            if (value != null) IdiomaActual = value;
        }

        public void OnError(Exception error) { }
        public void OnCompleted() { }

        protected string T(string clave) => SujetoIdioma.Actual.Traducir(clave);

        protected List<Idioma> Idiomas => BO_Idioma.ListarActivos();
        protected int IdiomaActualId => IdiomaActual?.Id ?? 0;
        protected string CodigoIdioma => IdiomaActual?.Codigo ?? "es";
        protected string UrlConIdioma(int idiomaId) => SelectorIdioma.UrlConIdioma(Request, idiomaId);

        protected bool UsuarioTienePatente(string codigo) => SesionSeguridad.TienePatente(codigo);

        protected string NombreUsuario => SesionSeguridad.NombreUsuario;
    }
}
