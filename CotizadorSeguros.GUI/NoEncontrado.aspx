<%@ Page Language="C#" CodeBehind="NoEncontrado.aspx.cs" Inherits="CotizadorSeguros.GUI.NoEncontrado" ClaveTitulo="NOENCONTRADO_TIT" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>" data-bs-theme="<%: Tema %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Página no encontrada - InsurMaster</title>
    <%-- Hojas de estilo con <link> (no con el bundle): asi la vista Diseno de Visual
         Studio tambien carga Bootstrap y Site.css. IIS sirve esta pagina en lugar de
         cualquier ruta inexistente (tambien en subcarpetas), asi que el code-behind
         pasa estas URLs a absolutas (ver UrlsAbsolutas). --%>
    <link ID="LnkIcono" runat="server" rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <link ID="LnkBootstrap" runat="server" href="~/Content/bootstrap.min.css" rel="stylesheet" />
    <link ID="LnkSite" runat="server" href="~/Content/Site.css" rel="stylesheet" />
</head>
<body class="bg-body-tertiary">
    <div class="container text-center" style="margin-top: 80px; max-width: 560px;">
        <div class="marca">
            <asp:Image ID="ImgLogo" runat="server" ImageUrl="~/Content/logo.svg" Width="44" Height="44" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
            <span>Insur<span class="marca-acento">Master</span></span>
        </div>
        <div class="codigo-error">404</div>
        <h4 class="mb-2"><asp:Label runat="server" Text="Página no encontrada" data-i18n="NOENCONTRADO_LBL_TITULO" /></h4>
        <p class="text-muted mb-4"><asp:Label runat="server" Text="La dirección que ingresaste no existe o fue movida." data-i18n="NOENCONTRADO_MSG" /></p>
        <asp:HyperLink ID="LnkInicio" runat="server" NavigateUrl="~/Default.aspx" CssClass="btn btn-primary" Text="Volver al inicio" data-i18n="ERROR_BTN_INICIO" />
    </div>
</body>
</html>
