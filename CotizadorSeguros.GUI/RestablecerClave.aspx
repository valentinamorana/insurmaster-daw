<%@ Page Language="C#" CodeBehind="RestablecerClave.aspx.cs" Inherits="CotizadorSeguros.GUI.RestablecerClave" ClaveTitulo="RESTABLECER_TIT" %>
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
        <div class="login-centro">
            <div class="login-tarjeta">
                <div class="login-marca">
                    <asp:Image runat="server" ImageUrl="~/Content/logo.svg" Width="64" Height="64" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
                    <span>Insur<span class="marca-acento">Master</span></span>
                </div>

                <h1 class="login-titulo"><asp:Label runat="server" Text="Elegí una contraseña nueva" data-i18n="RESTABLECER_TIT" /></h1>

                <asp:Panel ID="PanelMensaje" runat="server" CssClass="alert" Visible="false" role="alert">
                    <asp:Label ID="LblMensaje" runat="server" />
                </asp:Panel>

                <asp:Panel ID="PanelFormulario" runat="server" DefaultButton="BtnGuardar">
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtNueva" CssClass="form-label" Text="Contraseña nueva" data-i18n="CAMBIARCLAVE_LBL_NUEVA" />
                        <asp:TextBox ID="TxtNueva" runat="server" CssClass="form-control form-control-lg" TextMode="Password" autocomplete="new-password" autofocus="autofocus" />
                        <span class="form-text"><asp:Label runat="server" Text="Mínimo 8, con mayúscula, minúscula, número y símbolo." data-i18n="USUARIOS_LBL_AYUDA_CONTRASENA" /></span>
                        <asp:RequiredFieldValidator ID="RfvNueva" runat="server" ControlToValidate="TxtNueva"
                            ErrorMessage="Ingresá una contraseña" data-i18n="USUARIOS_VAL_CONTRASENA" CssClass="text-danger small" Display="Dynamic" />
                        <asp:RegularExpressionValidator ID="RevNueva" runat="server" ControlToValidate="TxtNueva"
                            ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).{8,}$"
                            ErrorMessage="No cumple la política de contraseñas" data-i18n="USUARIOS_VAL_CONTRASENA_POLITICA" CssClass="text-danger small" Display="Dynamic" />
                    </div>
                    <div class="mb-4">
                        <asp:Label runat="server" AssociatedControlID="TxtRepetir" CssClass="form-label" Text="Repetir contraseña nueva" data-i18n="CAMBIARCLAVE_LBL_REPETIR" />
                        <asp:TextBox ID="TxtRepetir" runat="server" CssClass="form-control form-control-lg" TextMode="Password" autocomplete="new-password" />
                        <asp:RequiredFieldValidator ID="RfvRepetir" runat="server" ControlToValidate="TxtRepetir"
                            ErrorMessage="Repetí la contraseña nueva" data-i18n="CAMBIARCLAVE_VAL_REPETIR" CssClass="text-danger small" Display="Dynamic" />
                        <asp:CompareValidator ID="CvRepetir" runat="server" ControlToValidate="TxtRepetir" ControlToCompare="TxtNueva"
                            Operator="Equal" Type="String"
                            ErrorMessage="Las contraseñas no coinciden" data-i18n="CAMBIARCLAVE_VAL_COINCIDEN" CssClass="text-danger small" Display="Dynamic" />
                    </div>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Guardar contraseña" data-i18n="RESTABLECER_BTN_GUARDAR" CssClass="btn btn-primary btn-lg w-100 login-btn"
                        OnClick="BtnGuardar_Click" />
                </asp:Panel>

                <p class="mt-3 mb-0 text-center">
                    <asp:HyperLink ID="LnkLogin" runat="server" NavigateUrl="~/Login.aspx" Text="Ir a iniciar sesión" data-i18n="RESTABLECER_LNK_LOGIN" />
                    <asp:PlaceHolder ID="PhPedirOtro" runat="server" Visible="false">
                        · <asp:HyperLink runat="server" NavigateUrl="~/RecuperarClave.aspx" Text="Pedir otro link" data-i18n="RESTABLECER_LNK_OTRO" />
                    </asp:PlaceHolder>
                </p>
            </div>
            <p class="login-pie"><asp:Label runat="server" Text="© 2026 InsurMaster. Todos los derechos reservados." data-i18n="MENU_FOOTER" /></p>
        </div>
    </main>
    </form>
    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
