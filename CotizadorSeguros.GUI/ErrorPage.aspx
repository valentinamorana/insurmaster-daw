<%@ Page Language="C#" CodeBehind="ErrorPage.aspx.cs" Inherits="CotizadorSeguros.GUI.ErrorPage" ClaveTitulo="ERROR_TIT" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Error - InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <%-- Hojas de estilo con <link> (no con el bundle): asi la vista Diseno de Visual
         Studio tambien carga Bootstrap y Site.css y muestra la pagina como en produccion. --%>
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" />
    <link href="~/Content/Site.css" rel="stylesheet" />
</head>
<body class="bg-light">
    <div class="container" style="margin-top: 80px;">
        <div class="marca">
            <asp:Image ID="ImgLogo" runat="server" ImageUrl="~/Content/logo.svg" Width="44" Height="44" CssClass="logo" AlternateText="" GenerateEmptyAlternateText="true" />
            <span>Insur<span class="marca-acento">Master</span></span>
        </div>
        <div class="alert alert-danger">
            <h4 class="alert-heading"><asp:Label runat="server" Text="Ha ocurrido un error" data-i18n="ERROR_LBL_TITULO" /></h4>
            <%-- El texto se carga en el code-behind (clave que dejo Global.asax en sesion). --%>
            <p><asp:Label ID="LblTextoError" runat="server" Text="Por favor, intente nuevamente." /></p>
            <hr/>
            <asp:HyperLink ID="LnkInicio" runat="server" NavigateUrl="~/Default.aspx" CssClass="btn btn-primary" Text="Volver al inicio" data-i18n="ERROR_BTN_INICIO" />
        </div>
    </div>
</body>
</html>
