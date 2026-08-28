<%@ Page Title="Backup" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="BackupRestore.aspx.cs" Inherits="CotizadorSeguros.GUI.BackupRestore" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-4">Backup y restore</h2>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
        <div class="card mb-4">
            <div class="card-body">
                <div class="row g-2 align-items-end">
                    <div class="col-md-9">
                        <label class="form-label small mb-1">Carpeta destino</label>
                        <asp:TextBox ID="TxtDirectorio" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvDirectorio" runat="server" ControlToValidate="TxtDirectorio"
                            ErrorMessage="Ruta requerida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="BkpForm" />
                        <asp:RegularExpressionValidator ID="RevDirectorio" runat="server" ControlToValidate="TxtDirectorio"
                            ValidationExpression="^([a-zA-Z]:\\|/)[^<>:&quot;|?*]*$"
                            ErrorMessage="Ruta inválida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="BkpForm" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="BtnBackup" runat="server" Text="Ejecutar backup"
                            CssClass="btn btn-primary w-100" OnClick="BtnBackup_Click"
                            ValidationGroup="BkpForm"
                            OnClientClick="return confirm('Ejecutar backup ahora?');" />
                    </div>
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-header d-flex justify-content-between align-items-center">
                <h5 class="card-title mb-0">Historial</h5>
                <asp:Button ID="BtnActualizar" runat="server" Text="Refrescar"
                    CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" OnClick="BtnActualizar_Click" />
            </div>
            <div class="card-body p-0 table-responsive">
                <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                              CssClass="table table-striped mb-0 align-middle"
                              DataKeyNames="Ruta" OnRowCommand="GridBackups_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="FechaBackup"   HeaderText="Fecha"   DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="EtiquetaTipo"  HeaderText="Tipo" />
                        <asp:BoundField DataField="TamanioFormateado" HeaderText="Tamano" ItemStyle-CssClass="text-end" />
                        <asp:BoundField DataField="Ruta"          HeaderText="Archivo" />
                        <asp:BoundField DataField="UsuarioSql"    HeaderText="Usuario" />
                        <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CommandName="Restaurar"
                                    CommandArgument='<%# Eval("Ruta") %>'
                                    CssClass="btn btn-sm btn-warning" Text="Restaurar"
                                    Visible='<%# (bool)Eval("EsCompleto") %>'
                                    OnClientClick="return confirm('Esto REEMPLAZA la base actual con este backup y desconecta a todos los usuarios. Esta accion no se puede deshacer. Continuar?');" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin backups.</div></EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </form>
</asp:Content>
