<%@ Page Language="C#" CodeBehind="Login.aspx.cs" Inherits="CotizadorSeguros.GUI.Login" ClaveTitulo="LOGIN_TITULO" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Login - InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="Content/logo.svg" />
    <%: Styles.Render("~/Content/css") %>
</head>
<body class="bg-light">
    <main class="container" style="margin-top: 80px;">
        <div class="row">
            <div class="col-md-4 offset-md-4">
                <div class="marca"><svg class="logo" width="44" height="44" viewBox="-130 -160 260 300" aria-hidden="true"><path d="M0 -150 L118 -108 C118 -10 92 78 0 132 C-92 78 -118 -10 -118 -108 Z" fill="#8b1e2d"/><path d="M-70 10 L-56 -24 C-52 -33 -45 -38 -35 -38 L35 -38 C45 -38 52 -33 56 -24 L70 10 C78 12 82 18 82 26 L82 44 C82 48 79 51 75 51 L-75 51 C-79 51 -82 48 -82 44 L-82 26 C-82 18 -78 12 -70 10 Z" fill="#fff"/><path d="M-50 6 L-40 -20 C-38 -25 -34 -27 -29 -27 L29 -27 C34 -27 38 -25 40 -20 L50 6 Z" fill="#8b1e2d"/><circle cx="-50" cy="51" r="17" fill="#22262b"/><circle cx="50" cy="51" r="17" fill="#22262b"/></svg><span>Insur<span class="marca-acento">Master</span></span></div>
                <div class="card border-primary shadow-sm">
                    <div class="card-header bg-primary text-white d-flex justify-content-between align-items-center">
                        <h1 class="h5 card-title mb-0"><%: T("LOGIN_TITULO") %></h1>
                        <% if (Idiomas.Count > 1) { %>
                        <select class="form-select form-select-sm w-auto" aria-label="<%: T("MENU_IDIOMA") %>"
                                onchange="window.location.href = this.value;">
                            <% foreach (var idioma in Idiomas) { %>
                                <option value="<%: UrlConIdioma(idioma.Id) %>" <%= idioma.Id == IdiomaActualId ? "selected" : "" %>><%: idioma.Nombre %></option>
                            <% } %>
                        </select>
                        <% } %>
                    </div>
                    <div class="card-body">
                        <form id="form1" runat="server">
                            <asp:Panel ID="PanelError" runat="server" CssClass="alert alert-danger" Visible="false">
                                <asp:Label ID="LblError" runat="server"></asp:Label>
                            </asp:Panel>

                            <div class="mb-3">
                                <label for="TxtUsuario" class="form-label"><%: T("LOGIN_USUARIO") %></label>
                                <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" placeholder="Usuario" data-i18n-placeholder="LOGIN_USUARIO"></asp:TextBox>
                                <asp:RequiredFieldValidator runat="server" ID="ValUsuario"
                                                          ControlToValidate="TxtUsuario"
                                                          ErrorMessage="Usuario requerido" data-i18n="LOGIN_VAL_USUARIO"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                                <asp:RegularExpressionValidator runat="server" ID="RevUsuario"
                                                          ControlToValidate="TxtUsuario"
                                                          ValidationExpression="^[a-zA-Z0-9._-]{3,50}$"
                                                          ErrorMessage="Usuario inválido" data-i18n="LOGIN_VAL_USUARIO_FORMATO"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                            </div>

                            <div class="mb-3">
                                <label for="TxtContrasena" class="form-label"><%: T("LOGIN_CONTRASENA") %></label>
                                <asp:TextBox ID="TxtContrasena" runat="server" TextMode="Password" CssClass="form-control" placeholder="Contraseña" data-i18n-placeholder="LOGIN_CONTRASENA"></asp:TextBox>
                                <asp:RequiredFieldValidator runat="server" ID="ValContrasena"
                                                          ControlToValidate="TxtContrasena"
                                                          ErrorMessage="Contraseña requerida" data-i18n="LOGIN_VAL_CONTRASENA"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                                <asp:RegularExpressionValidator runat="server" ID="RevContrasena"
                                                          ControlToValidate="TxtContrasena"
                                                          ValidationExpression="^.{6,}$"
                                                          ErrorMessage="Mínimo 6 caracteres" data-i18n="LOGIN_VAL_CONTRASENA_MIN"
                                                          CssClass="text-danger"
                                                          Display="Dynamic"/>
                            </div>

                            <asp:Button ID="BtnLogin" runat="server" Text="Ingresar" data-i18n="LOGIN_INGRESAR" CssClass="btn btn-primary w-100"
                                       OnClick="BtnLogin_Click"/>

                            <%-- Accesos rapidos por rol: solo para testeo del equipo, desactivados en el login real.
                            <asp:Panel ID="PanelAccesosRapidos" runat="server" Visible="false" CssClass="mt-3 border-top pt-3">
                                <div class="d-grid gap-2">
                                    <asp:Button runat="server" Text="Webmaster"  CommandArgument="webmaster"  CausesValidation="false" OnClick="BtnAccesoRapido_Click" CssClass="btn btn-outline-secondary btn-sm"/>
                                    <asp:Button runat="server" Text="Admin"       CommandArgument="admin"       CausesValidation="false" OnClick="BtnAccesoRapido_Click" CssClass="btn btn-outline-secondary btn-sm"/>
                                    <asp:Button runat="server" Text="Supervisor"  CommandArgument="supervisor"  CausesValidation="false" OnClick="BtnAccesoRapido_Click" CssClass="btn btn-outline-secondary btn-sm"/>
                                    <asp:Button runat="server" Text="Operador"    CommandArgument="operador"    CausesValidation="false" OnClick="BtnAccesoRapido_Click" CssClass="btn btn-outline-secondary btn-sm"/>
                                </div>
                            </asp:Panel> --%>
                        </form>
                    </div>
                </div>
            </div>
        </div>
    </main>

    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
