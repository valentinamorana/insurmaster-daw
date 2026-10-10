using System;
using System.Linq;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class Cotizaciones : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { "COTIZAR" };

        private readonly BO_Cotizacion _boCot = new BO_Cotizacion();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) Cargar();
        }

        private void Cargar()
        {
            var texto = TxtBuscar.Text.Trim();
            var estado = DdlFiltroEstado.SelectedValue;
            var lista = _boCot.Listar()
                .Where(c => Contiene(texto, c.NumeroCotizacion, c.Cliente?.NombreCompleto, c.Cliente?.Dni, c.Producto?.Nombre))
                .Where(c => estado == "" || EstadoEfectivo(c.Estado, c.VigenteHasta).ToString() == estado)
                .ToList();
            Grid.DataSource = lista;
            Grid.DataBind();
            LitTotal.Text = T("LBL_RESULTADOS", lista.Count);
        }

        protected void BtnBuscar_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void BtnLimpiar_Click(object sender, EventArgs e)
        {
            TxtBuscar.Text = "";
            DdlFiltroEstado.SelectedIndex = 0;
            Grid.PageIndex = 0;
            Cargar();
        }

        protected void Grid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            Cargar();
        }

        // Busqueda de texto libre: el termino tiene que aparecer en alguno de los campos.
        private static bool Contiene(string termino, params string[] campos) =>
            termino.Length == 0
            || campos.Any(c => c != null && c.IndexOf(termino, StringComparison.OrdinalIgnoreCase) >= 0);

        // Estado de negocio que ve el usuario: una cotizacion Activa con la vigencia
        // vencida se muestra (y se filtra) como Vencida. Ver BadgeEstado.
        private static EstadoCotizacion EstadoEfectivo(EstadoCotizacion estado, DateTime vigenteHasta) =>
            estado == EstadoCotizacion.Activa && vigenteHasta.Date < DateTime.Today ? EstadoCotizacion.Vencida : estado;

        // La cotizacion nunca se marca Vencida automaticamente (no hay proceso que lo
        // haga), asi que aca se muestra "Vencida" cuando sigue Activa pero la vigencia
        // ya paso: es el estado real de negocio de cara al usuario.
        protected string BadgeEstado(object estadoObj, object vigenteHastaObj)
        {
            var estado = (EstadoCotizacion)Convert.ToInt32(estadoObj);
            var vencida = Convert.ToDateTime(vigenteHastaObj).Date < DateTime.Today;

            string texto, css;
            if (estado == EstadoCotizacion.Activa && vencida) { texto = T("COTIZACIONES_EST_VENCIDA"); css = "bg-secondary"; }
            else switch (estado)
            {
                case EstadoCotizacion.Activa:     texto = T("COTIZACIONES_EST_ACTIVA"); css = "bg-success"; break;
                case EstadoCotizacion.Convertida: texto = T("COTIZACIONES_EST_CONVERTIDA"); css = "bg-primary"; break;
                case EstadoCotizacion.Vencida:    texto = T("COTIZACIONES_EST_VENCIDA"); css = "bg-secondary"; break;
                case EstadoCotizacion.Cancelada:  texto = T("COTIZACIONES_EST_CANCELADA"); css = "bg-dark"; break;
                default:                          texto = estado.ToString(); css = "bg-light text-dark"; break;
            }
            return $"<span class=\"badge {css}\">{System.Web.HttpUtility.HtmlEncode(texto)}</span>";
        }

        // Solo se ofrece emitir si sigue activa, no vencio, y el usuario puede emitir.
        protected bool PuedeEmitir(object estadoObj, object vigenteHastaObj)
        {
            var estado = (EstadoCotizacion)Convert.ToInt32(estadoObj);
            return estado == EstadoCotizacion.Activa
                   && Convert.ToDateTime(vigenteHastaObj).Date >= DateTime.Today
                   && UsuarioTienePatente("EMITIR_POLIZA");
        }
    }
}
