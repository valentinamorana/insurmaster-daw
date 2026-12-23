using System.Web.UI;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    public partial class CambiosRegistro : UserControl
    {
        // Lo llama la pagina al abrir el dialogo de edicion. La BO controla el permiso.
        public void Mostrar(string tabla, int registroId)
        {
            GridCambios.DataSource = BO_HistorialCambios.ListarDe(tabla, registroId);
            GridCambios.DataBind();
        }

        protected static string Usuario(object c) => BO_HistorialCambios.Usuario((AuditoriaCambio)c);
        protected static string Campo(object c) => BO_HistorialCambios.CampoTexto((AuditoriaCambio)c);
        protected static string Antes(object c) => BO_HistorialCambios.Valor((AuditoriaCambio)c, ((AuditoriaCambio)c).ValorAnterior);
        protected static string Despues(object c) => BO_HistorialCambios.Valor((AuditoriaCambio)c, ((AuditoriaCambio)c).ValorNuevo);
    }
}
