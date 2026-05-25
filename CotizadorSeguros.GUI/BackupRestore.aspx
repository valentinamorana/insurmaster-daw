<%@ Page Title="Backup" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="BackupRestore.aspx.cs" Inherits="CotizadorSeguros.GUI.BackupRestore" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-4">Backup</h2>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
        <div class="card mb-4">
            <div class="card-body">
                <div class="row g-2 align-items-end">
                    <div class="col-md-9">
                        <label class="form-label small mb-1">Carpeta destino</label>
                        <asp:TextBox ID="TxtDirectorio" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="BtnBackup" runat="server" Text="Ejecutar backup"
                            CssClass="btn btn-primary w-100" OnClick="BtnBackup_Click"
                            OnClientClick="return confirm('Ejecutar backup ahora?');" />
                    </div>
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-header d-flex justify-content-between align-items-center">
                <h5 class="card-title mb-0">Historial</h5>
                <asp:Button ID="BtnRefresh" runat="server" Text="Refrescar"
                    CssClass="btn btn-sm btn-outline-secondary" OnClick="BtnRefresh_Click" />
            </div>
            <div class="card-body p-0">
                <asp:GridView ID="GridBackups" runat="server" AutoGenerateColumns="false"
                              CssClass="table table-striped mb-0 align-middle">
                    <Columns>
                        <asp:BoundField DataField="FechaBackup"   HeaderText="Fecha"   DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="TipoLabel"     HeaderText="Tipo" />
                        <asp:BoundField DataField="TamanioFormat" HeaderText="Tamano" ItemStyle-CssClass="text-end" />
                        <asp:BoundField DataField="Path"          HeaderText="Archivo" />
                        <asp:BoundField DataField="UsuarioSql"    HeaderText="Usuario" />
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted">Sin backups.</div></EmptyDataTemplate>
                </asp:GridView>
            </div>
        </div>
    </form>
</asp:Content>
