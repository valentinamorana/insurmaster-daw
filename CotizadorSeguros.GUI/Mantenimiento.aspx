<%@ Page Title="Sistema en mantenimiento" Language="C#" AutoEventWireup="true" CodeBehind="Mantenimiento.aspx.cs" Inherits="CotizadorSeguros.GUI.Mantenimiento" ClaveTitulo="MANTENIMIENTO_TIT" %>

<!DOCTYPE html>
<html lang="<%: CodigoIdioma %>">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Sistema en mantenimiento</title>
    <link rel="icon" type="image/svg+xml" href="Content/logo.svg" />
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
</head>
<body class="bg-light">
    <form id="form1" runat="server">
        <div class="container" style="max-width: 840px; margin-top: 4rem;">
            <div class="text-center mb-4">
                <h1 class="h3 mb-2"><%: T("MANTENIMIENTO_TIT") %></h1>
                <p class="text-muted mb-0"><%: T("MANTENIMIENTO_SUB") %></p>
            </div>

            <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

            <asp:Panel ID="PanelWebmaster" runat="server" Visible="false">
                <div class="card mb-3">
                    <div class="card-header d-flex justify-content-between align-items-center">
                        <span><%: T("MANTENIMIENTO_LBL_DETECTADO") %></span>
                        <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
                    </div>
                    <div class="card-body p-0 table-responsive">
                        <%-- Paginada: tras un cambio de esquema o una manipulacion masiva la lista puede ser larga --%>
                        <asp:GridView ID="GridDetalle" runat="server" AutoGenerateColumns="false" CssClass="table table-sm mb-0 align-middle"
                            AllowPaging="true" PageSize="15" OnPageIndexChanging="GridDetalle_PageIndexChanging"
                            PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                            <Columns>
                                <asp:TemplateField HeaderText="Donde" AccessibleHeaderText="MANTENIMIENTO_COL_DONDE" HeaderStyle-Width="40%" ItemStyle-CssClass="text-nowrap">
                                    <ItemTemplate><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Ubicacion"))) %></strong></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Que paso" AccessibleHeaderText="MANTENIMIENTO_COL_QUE_PASO">
                                    <ItemTemplate><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Problema"))) %></ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="card mb-3">
                    <div class="card-body d-flex justify-content-between align-items-center">
                        <div>
                            <strong><%: T("MANTENIMIENTO_LBL_RECALCULAR") %></strong>
                            <div class="small text-muted"><%: T("MANTENIMIENTO_LBL_RECALCULAR_DESC") %></div>
                        </div>
                        <asp:Button ID="BtnRecalcular" runat="server" Text="Recalcular" data-i18n="MANTENIMIENTO_BTN_RECALCULAR"
                            CssClass="btn btn-warning" CausesValidation="false"
                            OnClick="BtnRecalcular_Click" />
                    </div>
                </div>

                <div class="card">
                    <div class="card-header"><%: T("MANTENIMIENTO_LBL_RESTAURAR") %></div>
                    <div class="card-body p-0 table-responsive">
                        <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                                      CssClass="table table-striped mb-0 align-middle"
                                      DataKeyNames="Ruta" OnRowCommand="GridBackups_RowCommand"
                                      AllowPaging="true" PageSize="10" OnPageIndexChanging="GridBackups_PageIndexChanging"
                                      PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                            <Columns>
                                <asp:BoundField DataField="FechaBackup"       HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:yyyy/MM/dd HH:mm}" />
                                <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="MANTENIMIENTO_COL_TIPO">
                                    <ItemTemplate><%#: TCodigo("BACKUP_TIPO_", Eval("Tipo")) %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" AccessibleHeaderText="MANTENIMIENTO_COL_TAMANO" ItemStyle-CssClass="text-end" />
                                <asp:BoundField DataField="Ruta"              HeaderText="Archivo" AccessibleHeaderText="MANTENIMIENTO_COL_ARCHIVO" />
                                <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server" CommandName="Restaurar"
                                            CommandArgument='<%# Eval("Ruta") %>'
                                            CssClass="btn btn-sm btn-warning" Text="Restaurar" data-i18n="MANTENIMIENTO_BTN_RESTAURAR"
                                            Visible='<%# (bool)Eval("EsCompleto") %>'
                                            OnClientClick='<%# ConfirmarRestaurar() %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate><div class="p-3 text-muted"><%# T("MANTENIMIENTO_VACIO") %></div></EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </asp:Panel>

            <div class="text-center mt-4">
                <a href="Logout.aspx" class="btn btn-link text-muted"><%: T("MANTENIMIENTO_BTN_CERRAR_SESION") %></a>
            </div>
        </div>
    </form>
</body>
</html>
