<%@ Page Language="C#" CodeBehind="Login.aspx.cs" Inherits="CotizadorSeguros.GUI.Login" ClaveTitulo="LOGIN_TITULO" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Login - InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <%-- Hojas de estilo con <link> (no con el bundle): asi la vista Diseno de Visual
         Studio tambien carga Bootstrap y Site.css y muestra la pagina como en produccion. --%>
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" />
    <link href="~/Content/Site.css" rel="stylesheet" />
</head>
<body class="login-body">
    <%-- Fondo con textura (grafito y bordo de la marca, grano y escudos tenues) y
         una tarjeta centrada con el formulario. El form envuelve toda la pagina
         porque el selector de idioma (DropDownList) tiene que estar dentro de el. --%>
    <form id="form1" runat="server">
    <main class="login-fondo">
        <asp:PlaceHolder ID="PhIdioma" runat="server">
            <div class="login-idioma">
                <%-- Cada opcion lleva la URL de la pagina con ?idioma=N: al elegir se
                     navega ahi (sin postback, no dispara las validaciones del form). --%>
                <asp:DropDownList ID="DdlIdioma" runat="server" EnableViewState="false" CssClass="form-select"
                    aria-label="Idioma" data-i18n-aria="MENU_IDIOMA" onchange="window.location.href = this.value;">
                    <asp:ListItem Text="Español" Value="" />
                </asp:DropDownList>
            </div>
        </asp:PlaceHolder>

        <div class="login-centro">
            <div class="login-tarjeta">
                <div class="login-marca">
                    <asp:Image ID="ImgLogo" runat="server" ImageUrl="~/Content/logo.svg" Width="64" Height="64" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
                    <span>Insur<span class="marca-acento">Master</span></span>
                </div>
                <p class="login-lema"><asp:Label runat="server" Text="Cotización y gestión de seguros de autos, en un solo lugar." data-i18n="LOGIN_LEMA" /></p>

                <h1 class="login-titulo"><asp:Label runat="server" Text="Iniciar sesión" data-i18n="LOGIN_TITULO" /></h1>
                <p class="login-subtitulo"><asp:Label runat="server" Text="Ingresá con tu usuario y contraseña para continuar." data-i18n="LOGIN_SUBTITULO" /></p>

                <asp:Panel ID="PanelError" runat="server" CssClass="alert alert-danger" Visible="false">
                    <asp:Label ID="LblError" runat="server"></asp:Label>
                </asp:Panel>

                <div class="mb-3">
                    <asp:Label runat="server" AssociatedControlID="TxtUsuario" CssClass="form-label" Text="Usuario" data-i18n="LOGIN_USUARIO" />
                    <div class="input-group input-group-lg login-input">
                        <span class="input-group-text" aria-hidden="true">
                            <asp:Image runat="server" ImageUrl="~/Content/iconos/usuario.svg" Width="22" Height="22" AlternateText="" GenerateEmptyAlternateText="true" />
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
                    <asp:Label runat="server" AssociatedControlID="TxtContrasena" CssClass="form-label" Text="Contraseña" data-i18n="LOGIN_CONTRASENA" />
                    <div class="input-group input-group-lg login-input">
                        <span class="input-group-text" aria-hidden="true">
                            <asp:Image runat="server" ImageUrl="~/Content/iconos/candado.svg" Width="22" Height="22" AlternateText="" GenerateEmptyAlternateText="true" />
                        </span>
                        <asp:TextBox ID="TxtContrasena" runat="server" TextMode="Password" CssClass="form-control" placeholder="Contraseña" data-i18n-placeholder="LOGIN_CONTRASENA"
                            autocomplete="current-password"></asp:TextBox>
                        <%-- Mostrar / ocultar la contrasena (lo maneja el script del final, sin postback).
                             data-mostrar / data-ocultar y el title se cargan traducidos en el code-behind. --%>
                        <asp:HyperLink ID="LnkVerClave" runat="server" ClientIDMode="Static" NavigateUrl="#" CssClass="btn login-ver-clave"
                            role="button" aria-pressed="false" aria-label="Mostrar contraseña" data-i18n-aria="LOGIN_MOSTRAR_CLAVE"
                            ToolTip="Mostrar contraseña">
                            <asp:Image runat="server" ImageUrl="~/Content/iconos/ojo.svg" Width="22" Height="22" AlternateText="" GenerateEmptyAlternateText="true" />
                        </asp:HyperLink>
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

                <p class="login-seguro">
                    <asp:Image runat="server" ImageUrl="~/Content/iconos/escudo.svg" Width="18" Height="18" AlternateText="" GenerateEmptyAlternateText="true" />
                    <asp:Label runat="server" Text="Acceso protegido. Tu actividad queda registrada en la bitácora." data-i18n="LOGIN_CONEXION_SEGURA" />
                </p>
            </div>

            <ul class="login-puntos" aria-label="InsurMaster">
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><asp:Label runat="server" Text="Cotizaciones individuales y de flota" data-i18n="LOGIN_PUNTO_1" /></li>
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><asp:Label runat="server" Text="Emisión y endosos de pólizas" data-i18n="LOGIN_PUNTO_2" /></li>
                <li><span class="login-punto-icono" aria-hidden="true">&#10003;</span><asp:Label runat="server" Text="Datos cifrados, bitácora y backups automáticos" data-i18n="LOGIN_PUNTO_3" /></li>
            </ul>
            <p class="login-pie"><asp:Label runat="server" Text="© 2026 InsurMaster. Todos los derechos reservados." data-i18n="MENU_FOOTER" /></p>
        </div>
    </main>
    </form>

    <script>
        // Mostrar / ocultar la contrasena.
        (function () {
            var boton = document.getElementById('LnkVerClave');
            var campo = document.getElementById('TxtContrasena');
            if (!boton || !campo) return;
            boton.addEventListener('click', function (e) {
                e.preventDefault(); // es un link a "#": que no navegue
                var mostrar = campo.type === 'password';
                campo.type = mostrar ? 'text' : 'password';
                var texto = boton.getAttribute(mostrar ? 'data-ocultar' : 'data-mostrar');
                boton.setAttribute('aria-label', texto);
                boton.title = texto;
                boton.setAttribute('aria-pressed', mostrar ? 'true' : 'false');
                campo.focus();
            });
            // Con role="button" tambien responde a la barra espaciadora, como un <button>.
            boton.addEventListener('keydown', function (e) {
                if (e.key === ' ' || e.key === 'Spacebar') { e.preventDefault(); boton.click(); }
            });
        })();
    </script>
    <%: Scripts.Render("~/bundles/bootstrap") %>
</body>
</html>
