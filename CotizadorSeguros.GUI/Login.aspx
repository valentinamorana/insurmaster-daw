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
<body class="login-body">
    <%-- Fondo con textura (grafito y bordo de la marca, grano y escudos tenues) y
         una tarjeta centrada con el formulario. --%>
    <main class="login-fondo">
        <% if (Idiomas.Count > 1) { %>
        <div class="login-idioma">
            <select class="form-select" aria-label="<%: T("MENU_IDIOMA") %>"
                    onchange="window.location.href = this.value;">
                <% foreach (var idioma in Idiomas) { %>
                    <option value="<%: UrlConIdioma(idioma.Id) %>" <%= idioma.Id == IdiomaActualId ? "selected" : "" %>><%: idioma.Nombre %></option>
                <% } %>
            </select>
        </div>
        <% } %>

        <div class="login-centro">
            <div class="login-tarjeta">
                <div class="login-marca">
                    <svg class="logo" width="64" height="64" viewBox="-130 -160 260 300" aria-hidden="true"><path d="M0 -150 L118 -108 C118 -10 92 78 0 132 C-92 78 -118 -10 -118 -108 Z" fill="#8b1e2d"/><path d="M-70 10 L-56 -24 C-52 -33 -45 -38 -35 -38 L35 -38 C45 -38 52 -33 56 -24 L70 10 C78 12 82 18 82 26 L82 44 C82 48 79 51 75 51 L-75 51 C-79 51 -82 48 -82 44 L-82 26 C-82 18 -78 12 -70 10 Z" fill="#fff"/><path d="M-50 6 L-40 -20 C-38 -25 -34 -27 -29 -27 L29 -27 C34 -27 38 -25 40 -20 L50 6 Z" fill="#8b1e2d"/><circle cx="-50" cy="51" r="17" fill="#22262b"/><circle cx="50" cy="51" r="17" fill="#22262b"/></svg>
                    <span>Insur<span class="marca-acento">Master</span></span>
                </div>
                <p class="login-lema"><%: T("LOGIN_LEMA") %></p>

                <h1 class="login-titulo"><%: T("LOGIN_TITULO") %></h1>
                <p class="login-subtitulo"><%: T("LOGIN_SUBTITULO") %></p>

                <form id="form1" runat="server">
                    <asp:Panel ID="PanelError" runat="server" CssClass="alert alert-danger" Visible="false">
                        <asp:Label ID="LblError" runat="server"></asp:Label>
                    </asp:Panel>

                    <div class="mb-3">
                        <label for="TxtUsuario" class="form-label"><%: T("LOGIN_USUARIO") %></label>
                        <div class="input-group input-group-lg login-input">
                            <span class="input-group-text" aria-hidden="true">
                                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>
                            </span>
                            <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" placeholder="Usuario" data-i18n-placeholder="LOGIN_USUARIO"
                                autocomplete="username" autofocus="autofocus"></asp:TextBox>
                        </div>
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

                    <div class="mb-4">
                        <label for="TxtContrasena" class="form-label"><%: T("LOGIN_CONTRASENA") %></label>
                        <div class="input-group input-group-lg login-input">
                            <span class="input-group-text" aria-hidden="true">
                                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg>
                            </span>
                            <asp:TextBox ID="TxtContrasena" runat="server" TextMode="Password" CssClass="form-control" placeholder="Contraseña" data-i18n-placeholder="LOGIN_CONTRASENA"
                                autocomplete="current-password"></asp:TextBox>
                            <button type="button" id="btnVerClave" class="btn login-ver-clave"
                                    aria-label="<%: T("LOGIN_MOSTRAR_CLAVE") %>" title="<%: T("LOGIN_MOSTRAR_CLAVE") %>"
                                    data-mostrar="<%: T("LOGIN_MOSTRAR_CLAVE") %>" data-ocultar="<%: T("LOGIN_OCULTAR_CLAVE") %>" aria-pressed="false">
                                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/></svg>
                            </button>
                        </div>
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

                    <asp:Button ID="BtnLogin" runat="server" Text="Ingresar" data-i18n="LOGIN_INGRESAR" CssClass="btn btn-primary btn-lg w-100 login-btn"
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

                <p class="login-seguro">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/></svg>
                    <span><%: T("LOGIN_CONEXION_SEGURA") %></span>
                </p>
            </div>

            <ul class="login-puntos" aria-label="InsurMaster">
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><%: T("LOGIN_PUNTO_1") %></li>
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><%: T("LOGIN_PUNTO_2") %></li>
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><%: T("LOGIN_PUNTO_3") %></li>
            </ul>
            <p class="login-pie"><%: T("MENU_FOOTER") %></p>
        </div>
    </main>

    <script>
        // Mostrar / ocultar la contrasena.
        (function () {
            var boton = document.getElementById('btnVerClave');
            var campo = document.getElementById('TxtContrasena');
            if (!boton || !campo) return;
            boton.addEventListener('click', function () {
                var mostrar = campo.type === 'password';
                campo.type = mostrar ? 'text' : 'password';
                var texto = boton.getAttribute(mostrar ? 'data-ocultar' : 'data-mostrar');
                boton.setAttribute('aria-label', texto);
                boton.title = texto;
                boton.setAttribute('aria-pressed', mostrar ? 'true' : 'false');
                campo.focus();
            });
        })();
    </script>
    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
