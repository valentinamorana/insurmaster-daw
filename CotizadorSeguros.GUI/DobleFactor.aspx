<%@ Page Language="C#" CodeBehind="DobleFactor.aspx.cs" Inherits="CotizadorSeguros.GUI.DobleFactor" ClaveTitulo="DOBLEFACTOR_TIT" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>" data-bs-theme="<%: Tema %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Verificación en dos pasos - InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" />
    <link href="~/Content/Site.css" rel="stylesheet" />
</head>
<body class="login-body">
    <%-- Segundo paso del login (M-02): el codigo de la app o, la primera vez, el alta
         del doble factor. Todavia no hay sesion: la crea el code-behind cuando el
         codigo es correcto. --%>
    <form id="form1" runat="server">
    <main class="login-fondo">
        <div class="login-centro">
            <div class="login-tarjeta">
                <div class="login-marca">
                    <asp:Image runat="server" ImageUrl="~/Content/logo.svg" Width="64" Height="64" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
                    <span>Insur<span class="marca-acento">Master</span></span>
                </div>

                <%-- ---------- Codigo (ya tiene el doble factor) ---------- --%>
                <asp:PlaceHolder ID="PhCodigo" runat="server">
                    <h1 class="login-titulo"><asp:Label runat="server" Text="Verificación en dos pasos" data-i18n="DOBLEFACTOR_TIT" /></h1>
                    <p class="login-subtitulo"><asp:Label runat="server" Text="Escribí el código de 6 dígitos que muestra tu app de autenticación. Si no tenés el celular, usá uno de tus códigos de recuperación." data-i18n="DOBLEFACTOR_SUB" /></p>
                </asp:PlaceHolder>

                <%-- ---------- Alta (primera vez) ---------- --%>
                <asp:PlaceHolder ID="PhAlta" runat="server" Visible="false">
                    <h1 class="login-titulo"><asp:Label runat="server" Text="Activá la verificación en dos pasos" data-i18n="DOBLEFACTOR_ALTA_TIT" /></h1>
                    <p class="login-subtitulo"><asp:Label runat="server" Text="Tu cuenta administra el sistema: además de la contraseña, vas a necesitar un código de tu celular." data-i18n="DOBLEFACTOR_ALTA_SUB" /></p>
                    <ol class="doblefactor-pasos">
                        <li><asp:Label runat="server" Text="Instalá Google Authenticator, Microsoft Authenticator u otra app compatible." data-i18n="DOBLEFACTOR_ALTA_PASO1" /></li>
                        <li><asp:Label runat="server" Text="Escaneá este código QR con la app." data-i18n="DOBLEFACTOR_ALTA_PASO2" /></li>
                        <li><asp:Label runat="server" Text="Escribí abajo el código de 6 dígitos que te muestra." data-i18n="DOBLEFACTOR_ALTA_PASO3" /></li>
                    </ol>
                    <div class="doblefactor-qr">
                        <asp:Image ID="ImgQr" runat="server" Width="200" Height="200" AlternateText="" />
                    </div>
                    <p class="small mb-1"><asp:Label runat="server" Text="¿No podés escanear? Cargá esta clave a mano (tipo: basada en el tiempo):" data-i18n="DOBLEFACTOR_ALTA_CLAVE" /></p>
                    <p class="doblefactor-clave"><asp:Literal ID="LitClave" runat="server" Mode="Encode" /></p>
                </asp:PlaceHolder>

                <%-- ---------- Webmaster fuera del servidor: clave de emergencia ---------- --%>
                <asp:PlaceHolder ID="PhClaveEmergencia" runat="server" Visible="false">
                    <h1 class="login-titulo"><asp:Label runat="server" Text="Activá la verificación en dos pasos" data-i18n="DOBLEFACTOR_ALTA_TIT" /></h1>
                    <asp:Panel ID="PanelSinClaveEmergencia" runat="server" CssClass="alert alert-warning" role="status">
                        <asp:Label runat="server" Text="El doble factor del webmaster solo se puede activar desde el propio servidor (localhost) o con la clave de emergencia, que no está configurada. Pedile a quien administra el servidor que lo haga." data-i18n="DOBLEFACTOR_EMERGENCIA_SIN_CLAVE" />
                    </asp:Panel>
                    <asp:Panel ID="PanelClaveEmergencia" runat="server" DefaultButton="BtnAutorizar">
                        <p class="login-subtitulo"><asp:Label runat="server" Text="El doble factor del webmaster solo se activa desde el propio servidor o con la clave de emergencia. Escribila para continuar." data-i18n="DOBLEFACTOR_EMERGENCIA_SUB" /></p>
                        <div class="mb-3">
                            <asp:Label runat="server" AssociatedControlID="TxtClaveEmergencia" CssClass="form-label" Text="Clave de emergencia" data-i18n="DOBLEFACTOR_LBL_EMERGENCIA" />
                            <asp:TextBox ID="TxtClaveEmergencia" runat="server" TextMode="Password" CssClass="form-control form-control-lg" MaxLength="200" autocomplete="off" />
                            <asp:RequiredFieldValidator runat="server" ID="RfvClaveEmergencia" ControlToValidate="TxtClaveEmergencia" ValidationGroup="Emergencia"
                                ErrorMessage="Escribí la clave de emergencia" data-i18n="DOBLEFACTOR_VAL_EMERGENCIA" CssClass="text-danger" Display="Dynamic" />
                        </div>
                        <asp:Button ID="BtnAutorizar" runat="server" Text="Continuar" data-i18n="DOBLEFACTOR_BTN_CONTINUAR_ALTA" ValidationGroup="Emergencia"
                            CssClass="btn btn-primary btn-lg w-100 login-btn" OnClick="BtnAutorizar_Click" />
                    </asp:Panel>
                    <p class="mt-3 mb-0 text-center">
                        <asp:LinkButton runat="server" CausesValidation="false" OnClick="LnkVolver_Click"
                            Text="Volver a iniciar sesión" data-i18n="DOBLEFACTOR_LNK_VOLVER" />
                    </p>
                </asp:PlaceHolder>

                <asp:Panel ID="PanelError" runat="server" CssClass="alert alert-danger" Visible="false" EnableViewState="false" role="alert">
                    <asp:Label ID="LblError" runat="server" />
                </asp:Panel>

                <%-- ---------- Formulario del codigo (los dos casos) ---------- --%>
                <asp:Panel ID="PanelFormulario" runat="server" DefaultButton="BtnVerificar">
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtCodigo" CssClass="form-label" Text="Código" data-i18n="DOBLEFACTOR_LBL_CODIGO" />
                        <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control form-control-lg doblefactor-codigo" MaxLength="11"
                            autocomplete="one-time-code" autofocus="autofocus" spellcheck="false" />
                        <asp:RequiredFieldValidator runat="server" ID="RfvCodigo" ControlToValidate="TxtCodigo"
                            ErrorMessage="Escribí el código" data-i18n="DOBLEFACTOR_VAL_CODIGO" CssClass="text-danger" Display="Dynamic" />
                        <asp:RegularExpressionValidator runat="server" ID="RevCodigo" ControlToValidate="TxtCodigo"
                            ValidationExpression="^\s*([0-9]{3}\s?[0-9]{3}|[A-Za-z0-9]{4}[-\s]?[A-Za-z0-9]{4})\s*$"
                            ErrorMessage="El código tiene 6 dígitos (o es un código de recuperación como ABCD-2345)" data-i18n="DOBLEFACTOR_VAL_FORMATO"
                            CssClass="text-danger" Display="Dynamic" />
                    </div>
                    <asp:Button ID="BtnVerificar" runat="server" Text="Verificar" data-i18n="DOBLEFACTOR_BTN_VERIFICAR"
                        CssClass="btn btn-primary btn-lg w-100 login-btn" OnClick="BtnVerificar_Click" />
                    <p class="mt-3 mb-0 text-center">
                        <asp:LinkButton ID="LnkVolver" runat="server" CausesValidation="false" OnClick="LnkVolver_Click"
                            Text="Volver a iniciar sesión" data-i18n="DOBLEFACTOR_LNK_VOLVER" />
                    </p>
                </asp:Panel>

                <%-- ---------- Codigos de recuperacion (despues del alta, una sola vez) ---------- --%>
                <asp:PlaceHolder ID="PhCodigos" runat="server" Visible="false">
                    <h1 class="login-titulo"><asp:Label runat="server" Text="Guardá tus códigos de recuperación" data-i18n="DOBLEFACTOR_CODIGOS_TIT" /></h1>
                    <div class="alert alert-warning" role="status">
                        <asp:Label runat="server" Text="Se muestran una sola vez. Cada uno sirve para entrar una vez si no tenés el celular. Guardalos en un lugar seguro." data-i18n="DOBLEFACTOR_CODIGOS_AVISO" />
                    </div>
                    <ul class="codigos-recuperacion list-unstyled">
                        <asp:Repeater ID="RepCodigos" runat="server">
                            <ItemTemplate><li><asp:Literal runat="server" Mode="Encode" Text='<%# Container.DataItem %>' /></li></ItemTemplate>
                        </asp:Repeater>
                    </ul>
                    <asp:HyperLink runat="server" NavigateUrl="~/Default.aspx" CssClass="btn btn-primary btn-lg w-100 login-btn"
                        Text="Ya los guardé, continuar" data-i18n="DOBLEFACTOR_BTN_CONTINUAR" />
                </asp:PlaceHolder>
            </div>

            <p class="login-pie"><asp:Label runat="server" Text="© 2026 InsurMaster. Todos los derechos reservados." data-i18n="MENU_FOOTER" /></p>
        </div>
    </main>
    </form>
    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
