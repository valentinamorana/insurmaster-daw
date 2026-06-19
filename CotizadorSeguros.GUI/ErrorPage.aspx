<%@ Page Language="C#" CodeBehind="ErrorPage.aspx.cs" Inherits="CotizadorSeguros.GUI.ErrorPage" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Error - CotizadorSeguros</title>
    <%: Styles.Render("~/Content/css") %>
</head>
<body class="bg-light">
    <div class="container" style="margin-top: 80px;">
        <div class="alert alert-danger">
            <h4 class="alert-heading">Ha ocurrido un error</h4>
            <p><%: Session["ErrorMessage"] ?? "Por favor, intente nuevamente." %></p>
            <hr/>
            <a href="Default.aspx" class="btn btn-primary">Volver al inicio</a>
        </div>
    </div>
</body>
</html>
