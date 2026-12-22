<%@ Page Language="C#" CodeBehind="RecuperarClave.aspx.cs" Inherits="CotizadorSeguros.GUI.RecuperarClave" ClaveTitulo="RECUPERAR_TIT" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>" data-bs-theme="<%: Tema %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta name="referrer" content="no-referrer" />
    <title>InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" />
    <link href="~/Content/Site.css" rel="stylesheet" />
</head>
<body class="login-body">
    <form id="form1" runat="server">
    <main class="login-fondo">
        <asp:PlaceHolder ID="PhIdioma" runat="server">
            <div class="login-idioma">
                <asp:DropDownList ID="DdlIdioma" runat="server" EnableViewState="false" CssClass="form-select"
                    aria-label="Idioma" data-i18n-aria="MENU_IDIOMA" onchange="window.location.href = this.value;">
                    <asp:ListItem Text="Español" Value="" />
                </asp:DropDownList>
            </div>
        </asp:PlaceHolder>

        <div class="login-centro">
            <div class="login-tarjeta">
                <div class="login-marca">
                    <asp:Image runat="server" ImageUrl="~/Content/logo.svg" Width="64" Height="64" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
                    <span>Insur<span class="marca-acento">Master</span></span>
                </div>

                <h1 class="login-titulo"><asp:Label runat="server" Text="Recuperar contraseña" data-i18n="RECUPERAR_TIT" /></h1>
                <p class="login-subtitulo"><asp:Label runat="server" Text="Ingresá tu usuario o tu correo y te enviamos un link para elegir una contraseña nueva." data-i18n="RECUPERAR_SUB" /></p>

                <asp:Panel ID="PanelMensaje" runat="server" CssClass="alert alert-info" Visible="false" role="status">
                    <asp:Label ID="LblMensaje" runat="server" />
                </asp:Panel>

                <asp:Panel ID="PanelFormulario" runat="server" DefaultButton="BtnEnviar">
                    <div class="mb-4">
                        <asp:Label runat="server" AssociatedControlID="TxtUsuario" CssClass="form-label" Text="Usuario o correo" data-i18n="RECUPERAR_LBL_USUARIO" />
                        <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control form-control-lg" MaxLength="254"
                            autocomplete="username" autofocus="autofocus" aria-describedby="ValUsuario" />
                        <asp:RequiredFieldValidator runat="server" ID="ValUsuario" ControlToValidate="TxtUsuario"
                            ErrorMessage="Ingresá tu usuario o tu correo" data-i18n="RECUPERAR_VAL_USUARIO" CssClass="text-danger" Display="Dynamic" />
                    </div>
                    <asp:Button ID="BtnEnviar" runat="server" Text="Enviar link" data-i18n="RECUPERAR_BTN_ENVIAR" CssClass="btn btn-primary btn-lg w-100 login-btn"
                        OnClick="BtnEnviar_Click" />
                </asp:Panel>

                <p class="mt-3 mb-0 text-center">
                    <asp:HyperLink runat="server" NavigateUrl="~/Login.aspx" Text="Volver a iniciar sesión" data-i18n="RECUPERAR_LNK_LOGIN" />
                </p>
            </div>
            <p class="login-pie"><asp:Label runat="server" Text="© 2026 InsurMaster. Todos los derechos reservados." data-i18n="MENU_FOOTER" /></p>
        </div>
    </main>
    </form>
    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
