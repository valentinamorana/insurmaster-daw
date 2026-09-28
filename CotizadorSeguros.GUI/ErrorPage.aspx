<%@ Page Language="C#" CodeBehind="ErrorPage.aspx.cs" Inherits="CotizadorSeguros.GUI.ErrorPage" ClaveTitulo="ERROR_TIT" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Error - CotizadorSeguros</title>
    <%: Styles.Render("~/Content/css") %>
</head>
<body class="bg-light">
    <div class="container" style="margin-top: 80px;">
        <div class="alert alert-danger">
            <h4 class="alert-heading"><%: T("ERROR_LBL_TITULO") %></h4>
            <p><%: Session["ErrorMessage"] ?? T("ERROR_MSG_DEFAULT") %></p>
            <hr/>
            <a href="Default.aspx" class="btn btn-primary"><%: T("ERROR_BTN_INICIO") %></a>
        </div>
    </div>
</body>
</html>
