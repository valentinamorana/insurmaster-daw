using System;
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
            if (!IsPostBack)
            {
                Grid.DataSource = _boCot.Listar();
                Grid.DataBind();
            }
        }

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
