<%@ Page Language="C#" CodeBehind="NoEncontrado.aspx.cs" Inherits="CotizadorSeguros.GUI.NoEncontrado" ClaveTitulo="NOENCONTRADO_TIT" %>
<%@ Import Namespace="System.Web.Optimization" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Página no encontrada - InsurMaster</title>
    <link rel="icon" type="image/svg+xml" href="/Content/logo.svg" />
    <%: Styles.Render("~/Content/css") %>
</head>
<body class="bg-light">
    <div class="container text-center" style="margin-top: 80px; max-width: 560px;">
        <div class="marca"><svg class="logo" width="44" height="44" viewBox="-130 -160 260 300" aria-hidden="true"><path d="M0 -150 L118 -108 C118 -10 92 78 0 132 C-92 78 -118 -10 -118 -108 Z" fill="#8b1e2d"/><path d="M-70 10 L-56 -24 C-52 -33 -45 -38 -35 -38 L35 -38 C45 -38 52 -33 56 -24 L70 10 C78 12 82 18 82 26 L82 44 C82 48 79 51 75 51 L-75 51 C-79 51 -82 48 -82 44 L-82 26 C-82 18 -78 12 -70 10 Z" fill="#fff"/><path d="M-50 6 L-40 -20 C-38 -25 -34 -27 -29 -27 L29 -27 C34 -27 38 -25 40 -20 L50 6 Z" fill="#8b1e2d"/><circle cx="-50" cy="51" r="17" fill="#22262b"/><circle cx="50" cy="51" r="17" fill="#22262b"/></svg><span>Insur<span class="marca-acento">Master</span></span></div>
        <div class="codigo-error">404</div>
        <h4 class="mb-2"><%: T("NOENCONTRADO_LBL_TITULO") %></h4>
        <p class="text-muted mb-4"><%: T("NOENCONTRADO_MSG") %></p>
        <a href="/Default.aspx" class="btn btn-primary"><%: T("ERROR_BTN_INICIO") %></a>
    </div>
</body>
</html>
