<%@ Page Title="Backup" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="BackupRestore.aspx.cs" Inherits="CotizadorSeguros.GUI.BackupRestore" ClaveTitulo="BACKUP_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-4"><asp:Label runat="server" Text="Backup y restore" data-i18n="BACKUP_TIT" /></h2>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <div class="card mb-4">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-9">
                    <asp:Label runat="server" AssociatedControlID="TxtDirectorio" CssClass="form-label small mb-1" Text="Carpeta destino" data-i18n="BACKUP_LBL_DIRECTORIO" />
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
            <asp:Label ID="LblUltimoBackup" runat="server" CssClass="d-block small text-muted mt-2" />

            <hr class="my-3" />
            <div class="d-flex flex-wrap align-items-center gap-2">
                <asp:Label runat="server" AssociatedControlID="TxtIntervaloLogin" CssClass="form-label small mb-0" Text="Backup al iniciar sesión: como máximo uno cada" data-i18n="BACKUP_LBL_INTERVALO_LOGIN" />
                <asp:TextBox ID="TxtIntervaloLogin" runat="server" CssClass="form-control form-control-sm" TextMode="Number"
                    min="0" max="1440" style="width: 6rem;" />
                <span class="small"><asp:Label runat="server" Text="minutos" data-i18n="BACKUP_LBL_MINUTOS" /></span>
                <asp:Button ID="BtnGuardarIntervalo" runat="server" Text="Guardar" data-i18n="BACKUP_BTN_GUARDAR_INTERVALO"
                    CssClass="btn btn-sm btn-outline-primary" OnClick="BtnGuardarIntervalo_Click" ValidationGroup="BkpIntervalo" />
                <asp:RequiredFieldValidator ID="RfvIntervalo" runat="server" ControlToValidate="TxtIntervaloLogin"
                    ErrorMessage="Ingresá un número de minutos entre 0 y 1440." data-i18n="BACKUP_VAL_INTERVALO"
                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="BkpIntervalo" />
                <asp:RangeValidator ID="RvIntervalo" runat="server" ControlToValidate="TxtIntervaloLogin"
                    Type="Integer" MinimumValue="0" MaximumValue="1440"
                    ErrorMessage="Ingresá un número de minutos entre 0 y 1440." data-i18n="BACKUP_VAL_INTERVALO"
                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="BkpIntervalo" />
            </div>
            <small class="d-block text-muted mt-1"><asp:Label runat="server" Text="0 = en todos los inicios de sesión. Los backups automáticos rotan sobre 7 archivos, uno por día de la semana (auto_lunes.bak … auto_domingo.bak): cada uno guarda el último backup de ese día. Los backups manuales no se pisan." data-i18n="BACKUP_AYUDA_INTERVALO_LOGIN" /></small>
        </div>
    </div>

    <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
            <h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Historial" data-i18n="BACKUP_LBL_HISTORIAL" /></h3>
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
                    <asp:BoundField DataField="FechaBackup"   HeaderText="Fecha"   AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="BACKUP_COL_TIPO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TCodigo("BACKUP_TIPO_", Eval("Tipo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" AccessibleHeaderText="BACKUP_COL_TAMANO" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                    <asp:BoundField DataField="Ruta"          HeaderText="Archivo" AccessibleHeaderText="BACKUP_COL_ARCHIVO" ItemStyle-CssClass="celda-ruta" HeaderStyle-CssClass="celda-ruta" />
                    <asp:BoundField DataField="UsuarioSql"    HeaderText="Usuario" AccessibleHeaderText="BACKUP_COL_USUARIO" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CommandName="Restaurar"
                                CommandArgument='<%# Eval("Ruta") %>'
                                CssClass="btn btn-sm btn-outline-danger icono icono-restaurar" Text="Restaurar" data-i18n="BACKUP_BTN_RESTAURAR"
                                Visible='<%# (bool)Eval("EsCompleto") %>'
                                OnClientClick='<%# ConfirmarRestaurar(Eval("Ruta"), Eval("FechaBackup")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin backups." data-i18n="BACKUP_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
