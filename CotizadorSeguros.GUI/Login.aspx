<%@ Page Language="C#" CodeBehind="Login.aspx.cs" Inherits="CotizadorSeguros.GUI.Login" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Login - CotizadorSeguros</title>
    <%: Styles.Render("~/Content/css") %>
</head>
<body class="bg-light">
    <div class="container" style="margin-top: 80px;">
        <div class="row">
            <div class="col-md-4 offset-md-4">
                <div class="card border-primary shadow-sm">
                    <div class="card-header bg-primary text-white">
                        <h5 class="card-title mb-0">Iniciar sesión</h5>
                    </div>
                    <div class="card-body">
                        <form id="form1" runat="server">
                            <asp:Panel ID="PanelError" runat="server" CssClass="alert alert-danger" Visible="false">
                                <asp:Label ID="LblError" runat="server"></asp:Label>
                            </asp:Panel>

                            <div class="mb-3">
                                <label for="TxtUsuario" class="form-label">Usuario</label>
                                <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" placeholder="Usuario"></asp:TextBox>
                                <asp:RequiredFieldValidator runat="server" ID="ValUsuario"
                                                          ControlToValidate="TxtUsuario"
                                                          ErrorMessage="Usuario requerido"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                                <asp:RegularExpressionValidator runat="server" ID="RevUsuario"
                                                          ControlToValidate="TxtUsuario"
                                                          ValidationExpression="^[a-zA-Z0-9._-]{3,50}$"
                                                          ErrorMessage="Usuario inválido"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                            </div>

                            <div class="mb-3">
                                <label for="TxtPassword" class="form-label">Contraseña</label>
                                <asp:TextBox ID="TxtPassword" runat="server" TextMode="Password" CssClass="form-control" placeholder="Contraseña"></asp:TextBox>
                                <asp:RequiredFieldValidator runat="server" ID="ValPassword"
                                                          ControlToValidate="TxtPassword"
                                                          ErrorMessage="Contraseña requerida"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                                <asp:RegularExpressionValidator runat="server" ID="RevPassword"
                                                          ControlToValidate="TxtPassword"
                                                          ValidationExpression="^.{6,}$"
                                                          ErrorMessage="Mínimo 6 caracteres"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                            </div>

                            <asp:Button ID="BtnLogin" runat="server" Text="Ingresar" CssClass="btn btn-primary w-100"
                                       OnClick="BtnLogin_Click"/>
                        </form>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
