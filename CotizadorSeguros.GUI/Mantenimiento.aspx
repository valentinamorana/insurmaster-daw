<%@ Page Title="Sistema en mantenimiento" Language="C#" AutoEventWireup="true" CodeBehind="Mantenimiento.aspx.cs" Inherits="CotizadorSeguros.GUI.Mantenimiento" ClaveTitulo="MANTENIMIENTO_TIT" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>" data-bs-theme="<%: Tema %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Sistema en mantenimiento</title>
    <link rel="icon" type="image/svg+xml" href="~/Content/logo.svg" />
    <%-- Bootstrap local con <link> (no CDN ni bundle): asi la vista Diseno de Visual Studio
         tambien lo carga. Site.css no se incluye: su padding-top para la barra fija y los
         colores de la marca cambiarian el aspecto de esta pantalla. --%>
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" />
</head>
<body class="bg-body-tertiary">
    <form id="form1" runat="server">
        <div class="container" style="max-width: 840px; margin-top: 4rem;">
            <div class="text-center mb-4">
                <h1 class="h3 mb-2"><asp:Label runat="server" Text="Sistema en mantenimiento" data-i18n="MANTENIMIENTO_TIT" /></h1>
                <p class="text-muted mb-0"><asp:Label runat="server" Text="El servicio no está disponible en este momento." data-i18n="MANTENIMIENTO_SUB" /></p>
            </div>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

            <asp:Panel ID="PanelWebmaster" runat="server" Visible="false">
                <div class="card mb-3">
                    <div class="card-header d-flex justify-content-between align-items-center">
                        <span><asp:Label runat="server" Text="Qué se detectó" data-i18n="MANTENIMIENTO_LBL_DETECTADO" /></span>
                        <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
                    </div>
                    <div class="card-body p-0 table-responsive">
                        <%-- Paginada: tras un cambio de esquema o una manipulacion masiva la lista puede ser larga --%>
                        <asp:GridView ID="GridDetalle" runat="server" AutoGenerateColumns="false" CssClass="table table-sm mb-0 align-middle"
                            AllowPaging="true" PageSize="15" OnPageIndexChanging="GridDetalle_PageIndexChanging"
                            PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                            <Columns>
                                <asp:TemplateField HeaderText="Donde" AccessibleHeaderText="MANTENIMIENTO_COL_DONDE" HeaderStyle-Width="40%" ItemStyle-CssClass="text-nowrap">
                                    <ItemTemplate><strong><asp:Literal runat="server" Mode="Encode" Text='<%# Convert.ToString(Eval("Ubicacion")) %>' /></strong></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Que paso" AccessibleHeaderText="MANTENIMIENTO_COL_QUE_PASO">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Convert.ToString(Eval("Problema")) %>' /></ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="card mb-3">
                    <div class="card-body d-flex justify-content-between align-items-center">
                        <div>
                            <strong><asp:Label runat="server" Text="Recalcular dígito verificador" data-i18n="MANTENIMIENTO_LBL_RECALCULAR" /></strong>
                            <div class="small text-muted"><asp:Label runat="server" Text="Aceptar los datos actuales como correctos." data-i18n="MANTENIMIENTO_LBL_RECALCULAR_DESC" /></div>
                        </div>
                        <asp:Button ID="BtnRecalcular" runat="server" Text="Recalcular" data-i18n="MANTENIMIENTO_BTN_RECALCULAR"
                            CssClass="btn btn-outline-danger" CausesValidation="false"
                            OnClick="BtnRecalcular_Click" />
                    </div>
                    <%-- Si las diferencias tocan usuarios o permisos no se ofrece Recalcular
                         (seria aceptar como correctos permisos cambiados por fuera): solo restaurar. --%>
                    <asp:Panel ID="PanelRecalcularBloqueado" runat="server" Visible="false" CssClass="card-footer small text-danger">
                        <asp:Label ID="LblRecalcularBloqueado" runat="server"
                            Text="Las diferencias afectan a usuarios o permisos: no se pueden aceptar como correctas. Restaurá un backup."
                            data-i18n="MANTENIMIENTO_LBL_RECALCULAR_BLOQUEADO" />
                    </asp:Panel>
                </div>

                <div class="card">
                    <div class="card-header"><asp:Label runat="server" Text="Restaurar desde backup" data-i18n="MANTENIMIENTO_LBL_RESTAURAR" /></div>
                    <div class="card-body p-0 table-responsive">
                        <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                                      CssClass="table table-striped mb-0 align-middle"
                                      DataKeyNames="Ruta" OnRowCommand="GridBackups_RowCommand"
                                      AllowPaging="true" PageSize="10" OnPageIndexChanging="GridBackups_PageIndexChanging"
                                      PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                            <Columns>
                                <asp:BoundField DataField="FechaBackup"       HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                                <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="MANTENIMIENTO_COL_TIPO">
                                    <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TCodigo("BACKUP_TIPO_", Eval("Tipo")) %>' /></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" AccessibleHeaderText="MANTENIMIENTO_COL_TAMANO" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                                <asp:BoundField DataField="Ruta"              HeaderText="Archivo" AccessibleHeaderText="MANTENIMIENTO_COL_ARCHIVO" ItemStyle-CssClass="celda-ruta" HeaderStyle-CssClass="celda-ruta" />
                                <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CommandName="Restaurar"
                                            CommandArgument='<%# Eval("Ruta") %>'
                                            CssClass="btn btn-sm btn-outline-danger icono icono-restaurar" Text="Restaurar" data-i18n="MANTENIMIENTO_BTN_RESTAURAR"
                                            Visible='<%# (bool)Eval("EsCompleto") %>'
                                            OnClientClick='<%# ConfirmarRestaurar(Eval("Ruta"), Eval("FechaBackup")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin backups disponibles." data-i18n="MANTENIMIENTO_VACIO" /></div></EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </asp:Panel>

            <div class="text-center mt-4">
                <%-- Postback, no link a Logout.aspx: cerrar sesion por GET era CSRF. --%>
                <asp:LinkButton ID="LnkCerrarSesion" runat="server" CssClass="btn btn-link text-muted" Text="Cerrar sesión" data-i18n="MANTENIMIENTO_BTN_CERRAR_SESION"
                    CausesValidation="false" OnClick="LnkCerrarSesion_Click" />
            </div>
        </div>
    </form>
    <%-- Modal de confirmacion de acciones peligrosas (D-04): esta pagina no usa el
         master, asi que carga Bootstrap y el script por su cuenta. --%>
    <script src="<%: ResolveUrl("~/Scripts/bootstrap.bundle.min.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/confirmacion.js") %>"></script>
</body>
</html>
