using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;

namespace CotizadorSeguros.GUI
{
    // Administracion de las respuestas del asistente de ayuda (RF-04). Exige
    // ABM_CHATBOT; la BO la vuelve a controlar en cada operacion. No hay baja fisica:
    // una respuesta se desactiva.
    public partial class ChatbotRespuestas : PaginaSegura
    {
        protected override string[] PatentesRequeridas => new[] { BO_Chatbot.PatenteAbmChatbot };

        private const string ModalRespuesta = "modalRespuesta";
        private readonly BO_Chatbot _bo = new BO_Chatbot();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LlenarPatentes();
                Cargar();
            }
        }

        private void Cargar()
        {
            GridRespuestas.DataSource = _bo.Listar();
            GridRespuestas.DataBind();
        }

        private void LlenarPatentes()
        {
            DdlPatente.Items.Clear();
            DdlPatente.Items.Add(new ListItem(T("CHATBOTADM_LBL_TODOS"), ""));
            foreach (var p in new BO_Patente().ListarPatentes().OrderBy(x => x.Codigo))
                DdlPatente.Items.Add(new ListItem(PatenteTexto(p.Codigo), p.Codigo));
        }

        protected string PatenteTexto(object codigo)
        {
            var c = codigo as string;
            if (string.IsNullOrEmpty(c)) return T("CHATBOTADM_LBL_TODOS");
            var nombre = T("PATENTE_" + c);
            return nombre == "PATENTE_" + c ? c : nombre + " (" + c + ")";
        }

        protected void BtnNueva_Click(object sender, EventArgs e)
        {
            HfId.Value = "0";
            PnlCodigo.Visible = true;
            TxtCodigo.Text = TxtPalabras.Text = TxtPreguntaEs.Text = TxtPreguntaEn.Text = TxtRespuestaEs.Text = TxtRespuestaEn.Text = "";
            DdlPatente.SelectedValue = "";
            ChkActiva.Checked = true;
            Etiquetar(tituloRespuesta, "CHATBOTADM_TIT_NUEVA");
            AbrirModal(ModalRespuesta);
        }

        protected void GridRespuestas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Editar") return;
            try
            {
                var r = _bo.ObtenerPorId(LeerId(e.CommandArgument?.ToString()));
                if (r == null) return;
                HfId.Value = r.Id.ToString();
                PnlCodigo.Visible = false;
                TxtPalabras.Text = r.PalabrasClave;
                DdlPatente.SelectedValue = DdlPatente.Items.FindByValue(r.PatenteRequerida ?? "") != null ? (r.PatenteRequerida ?? "") : "";
                ChkActiva.Checked = r.Activo;
                var es = _bo.TextosDe(r, "es");
                var en = _bo.TextosDe(r, "en");
                TxtPreguntaEs.Text = es.Pregunta; TxtRespuestaEs.Text = es.Respuesta;
                TxtPreguntaEn.Text = en.Pregunta; TxtRespuestaEn.Text = en.Respuesta;
                Etiquetar(tituloRespuesta, "CHATBOTADM_TIT_EDITAR", r.Id);
                AbrirModal(ModalRespuesta);
            }
            catch (Exception ex) { Mensaje(MensajeError(ex), "alert-danger"); }
        }

        protected void BtnGuardar_Click(object sender, EventArgs e)
        {
            var id = LeerId(HfId.Value);
            PnlCodigo.Visible = id == 0;
            if (!Page.IsValid) { AbrirModal(ModalRespuesta, limpiarValidacion: false); return; }
            try
            {
                var r = new ChatbotRespuesta
                {
                    Id = id,
                    PalabrasClave = TxtPalabras.Text,
                    PatenteRequerida = DdlPatente.SelectedValue,
                    Activo = ChkActiva.Checked
                };
                var textos = new Dictionary<string, TextoChatbot>
                {
                    { "es", new TextoChatbot { Pregunta = TxtPreguntaEs.Text, Respuesta = TxtRespuestaEs.Text } },
                    { "en", new TextoChatbot { Pregunta = TxtPreguntaEn.Text, Respuesta = TxtRespuestaEn.Text } }
                };
                _bo.Guardar(r, TxtCodigo.Text, textos);
                HfId.Value = "0";
                Mensaje(T("CHATBOTADM_MSG_GUARDADA"), "alert-success");
                Cargar();
            }
            catch (Exception ex)
            {
                PanelError.Visible = true;
                PanelError.Controls.Clear();
                PanelError.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(MensajeError(ex))));
                Etiquetar(tituloRespuesta, id == 0 ? "CHATBOTADM_TIT_NUEVA" : "CHATBOTADM_TIT_EDITAR", id == 0 ? null : (object)id);
                AbrirModal(ModalRespuesta);
            }
        }

        private void Mensaje(string texto, string css)
        {
            PanelMensaje.Visible = true;
            PanelMensaje.CssClass = "alert " + css;
            PanelMensaje.Controls.Clear();
            PanelMensaje.Controls.Add(new System.Web.UI.LiteralControl(HttpUtility.HtmlEncode(texto)));
        }
    }
}
