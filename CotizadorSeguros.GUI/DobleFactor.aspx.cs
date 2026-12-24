using System;
using System.Collections.Generic;
using System.Web;
using CotizadorSeguros.BO;
using CotizadorSeguros.Entity;
using QRCoder;

namespace CotizadorSeguros.GUI
{
    // Segundo paso del login (M-02). Llega aca quien dio la contrasena correcta y
    // tiene WEBMASTER o ABM_USUARIO (Login.aspx deja el paso pendiente en la sesion
    // de ASP.NET, por 5 minutos). La sesion se crea recien cuando el codigo es valido.
    public partial class DobleFactor : PaginaTraducible
    {
        private int _usuarioId;
        private PasoAcceso _paso;

        protected override void VerificarAcceso()
        {
            // Con sesion ya no hay segundo paso (los codigos de recuperacion se muestran
            // en la misma respuesta del alta). Sin paso pendiente, o vencido, al login.
            if (SesionSeguridad.HaySesion)
            {
                DenegarAcceso("Default.aspx");
                return;
            }
            var id = SesionSeguridad.UsuarioSegundoPaso(out _paso);
            if (!id.HasValue)
            {
                DenegarAcceso("Login.aspx");
                return;
            }
            _usuarioId = id.Value;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            var esAlta = _paso == PasoAcceso.AltaDobleFactor;
            PhAlta.Visible = esAlta;
            PhCodigo.Visible = !esAlta;
            if (!esAlta) return;

            // Webmaster fuera del servidor: primero la clave de emergencia (la BO la vuelve
            // a controlar en cada paso del alta).
            if (new BO_DobleFactor().PideClaveEmergencia(_usuarioId) && SesionSeguridad.ClaveEmergenciaSegundoPaso == null)
            {
                PhAlta.Visible = false;
                PanelFormulario.Visible = false;
                PhClaveEmergencia.Visible = true;
                var configurada = BO_DobleFactor.ClaveEmergenciaConfigurada;
                PanelClaveEmergencia.Visible = configurada;
                PanelSinClaveEmergencia.Visible = !configurada;
                return;
            }
            MostrarAlta();
        }

        protected void BtnAutorizar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid || _usuarioId <= 0) return;
            var clave = TxtClaveEmergencia.Text;
            TxtClaveEmergencia.Text = "";
            var r = new BO_Usuario().AutorizarAltaDobleFactor(_usuarioId, clave);
            if (!r.RequiereSegundoPaso)
            {
                MostrarError(r.MensajeError);
                return;
            }
            SesionSeguridad.GuardarClaveEmergenciaSegundoPaso(clave);
            Response.Redirect("DobleFactor.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // QR (otpauth://) y la clave para cargar a mano. El QR se arma aca (QRCoder,
        // licencia MIT) como PNG embebido: la clave no sale del servidor hacia otro sitio.
        private void MostrarAlta()
        {
            try
            {
                var datos = new BO_DobleFactor().PrepararAlta(_usuarioId, SesionSeguridad.ClaveEmergenciaSegundoPaso,
                    SesionSeguridad.SecretoAltaSegundoPaso);
                SesionSeguridad.GuardarSecretoAltaSegundoPaso(datos.Secreto);
                LitClave.Text = datos.ClaveManual;
                using (var generador = new QRCodeGenerator())
                using (var qr = generador.CreateQrCode(datos.UriOtpAuth, QRCodeGenerator.ECCLevel.M))
                {
                    var png = new PngByteQRCode(qr).GetGraphic(6);
                    ImgQr.ImageUrl = "data:image/png;base64," + Convert.ToBase64String(png);
                }
                ImgQr.AlternateText = T("DOBLEFACTOR_ALTA_QR_ALT");
            }
            catch (ExcepcionNegocio ex)
            {
                SesionSeguridad.TerminarSegundoPaso();
                MostrarError(ex.Message);
                PhAlta.Visible = false;
                PanelFormulario.Visible = false;
            }
        }

        protected void BtnVerificar_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid || _usuarioId <= 0) return;
            var bo = new BO_Usuario();
            List<string> codigos = null;
            var resultado = _paso == PasoAcceso.AltaDobleFactor
                ? bo.ConfirmarAltaDobleFactor(_usuarioId, SesionSeguridad.SecretoAltaSegundoPaso, TxtCodigo.Text, out codigos,
                                               SesionSeguridad.ClaveEmergenciaSegundoPaso)
                : bo.CompletarDobleFactor(_usuarioId, TxtCodigo.Text);
            TxtCodigo.Text = "";

            if (!resultado.Exito)
            {
                MostrarError(resultado.MensajeError);
                return;
            }

            Login.CompletarIngreso(resultado.Usuario);

            if (codigos != null)
            {
                // Alta: se muestran los codigos una sola vez, ya con la sesion iniciada.
                PhAlta.Visible = false;
                PhCodigo.Visible = false;
                PanelFormulario.Visible = false;
                PhCodigos.Visible = true;
                RepCodigos.DataSource = codigos;
                RepCodigos.DataBind();
                return;
            }

            Response.Redirect("Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void LnkVolver_Click(object sender, EventArgs e)
        {
            SesionSeguridad.TerminarSegundoPaso();
            Response.Redirect("Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void AvisarFormularioRechazado(string texto) => MostrarError(texto);

        private void MostrarError(string texto)
        {
            PanelError.Visible = true;
            LblError.Text = HttpUtility.HtmlEncode(texto);
        }
    }
}
