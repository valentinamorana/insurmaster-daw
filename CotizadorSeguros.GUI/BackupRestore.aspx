<%@ Page Title="Backup" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="BackupRestore.aspx.cs" Inherits="CotizadorSeguros.GUI.BackupRestore" ClaveTitulo="BACKUP_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-4"><%: T("BACKUP_TIT") %></h2>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
        <div class="card mb-4">
            <div class="card-body">
                <div class="row g-2 align-items-end">
                    <div class="col-md-9">
                        <label class="form-label small mb-1"><%: T("BACKUP_LBL_DIRECTORIO") %></label>
                        <asp:TextBox ID="TxtDirectorio" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvDirectorio" runat="server" ControlToValidate="TxtDirectorio"
                            ErrorMessage="Ruta requerida" data-i18n="BACKUP_VAL_RUTA" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="BkpForm" />
                        <asp:RegularExpressionValidator ID="RevDirectorio" runat="server" ControlToValidate="TxtDirectorio"
                            ValidationExpression="^([a-zA-Z]:\\|/)[^<>:&quot;|?*]*$"
                            ErrorMessage="Ruta inválida" data-i18n="BACKUP_VAL_RUTA_FORMATO" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="BkpForm" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="BtnBackup" runat="server" Text="Ejecutar backup" data-i18n="BACKUP_BTN_EJECUTAR"
                            CssClass="btn btn-primary w-100" OnClick="BtnBackup_Click"
                            ValidationGroup="BkpForm" />
                    </div>
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-header d-flex justify-content-between align-items-center">
                <h3 class="h5 card-title mb-0"><%: T("BACKUP_LBL_HISTORIAL") %></h3>
                <asp:Button ID="BtnActualizar" runat="server" Text="Refrescar" data-i18n="BACKUP_BTN_REFRESCAR"
                    CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" OnClick="BtnActualizar_Click" />
            </div>
            <div class="card-body p-0 table-responsive">
                <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                              CssClass="table table-striped mb-0 align-middle"
                              DataKeyNames="Ruta" OnRowCommand="GridBackups_RowCommand"
                              AllowPaging="true" PageSize="10" OnPageIndexChanging="GridBackups_PageIndexChanging"
                              PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="FechaBackup"   HeaderText="Fecha"   AccessibleHeaderText="COL_FECHA" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="BACKUP_COL_TIPO">
                            <ItemTemplate><%#: TCodigo("BACKUP_TIPO_", Eval("Tipo")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" AccessibleHeaderText="BACKUP_COL_TAMANO" ItemStyle-CssClass="text-end" />
                        <asp:BoundField DataField="Ruta"          HeaderText="Archivo" AccessibleHeaderText="BACKUP_COL_ARCHIVO" />
                        <asp:BoundField DataField="UsuarioSql"    HeaderText="Usuario" AccessibleHeaderText="BACKUP_COL_USUARIO" />
                        <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CommandName="Restaurar"
                                    CommandArgument='<%# Eval("Ruta") %>'
                                    CssClass="btn btn-sm btn-warning" Text="Restaurar" data-i18n="BACKUP_BTN_RESTAURAR"
                                    Visible='<%# (bool)Eval("EsCompleto") %>'
                                    OnClientClick='<%# ConfirmarRestaurar() %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted"><%# T("BACKUP_VACIO") %></div></EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </form>
</asp:Content>
