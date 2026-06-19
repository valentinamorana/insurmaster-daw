<%@ Page Title="Usuarios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Usuarios.aspx.cs" Inherits="CotizadorSeguros.GUI.Usuarios" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Usuarios</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>
    <form runat="server">
    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Nuevo usuario</h5></div>
                <div class="card-body">
                    <div class="mb-3"><label class="form-label">Nombre de usuario</label>
                        <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvUsuario" runat="server" ControlToValidate="TxtUsuario"
                            ErrorMessage="Usuario requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" />
                        <asp:RegularExpressionValidator ID="RevUsuario" runat="server" ControlToValidate="TxtUsuario"
                            ValidationExpression="^[a-zA-Z0-9._-]{3,50}$"
                            ErrorMessage="Usuario inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" /></div>
                    <div class="mb-3"><label class="form-label">Email</label>
                        <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvEmail" runat="server" ControlToValidate="TxtEmail"
                            ErrorMessage="Email requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" />
                        <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                            ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                            ErrorMessage="Email inválido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" /></div>
                    <div class="mb-3"><label class="form-label">Password (min 6)</label>
                        <asp:TextBox ID="TxtContrasena" runat="server" CssClass="form-control" TextMode="Password" />
                        <asp:RequiredFieldValidator ID="RfvContrasena" runat="server" ControlToValidate="TxtContrasena"
                            ErrorMessage="Password requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" />
                        <asp:RegularExpressionValidator ID="RevContrasena" runat="server" ControlToValidate="TxtContrasena"
                            ValidationExpression="^(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&amp;]).{6,}$"
                            ErrorMessage="Mínimo 6, con mayúscula, número y símbolo" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" /></div>
                    <div class="mb-3"><label class="form-label">Familia / Rol inicial</label>
                        <asp:DropDownList ID="DdlFamilia" runat="server" CssClass="form-select" />
                        <asp:RequiredFieldValidator ID="RfvFamilia" runat="server" ControlToValidate="DdlFamilia"
                            InitialValue="0" ErrorMessage="Seleccione un rol" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="UsuarioForm" /></div>
                    <asp:Button ID="BtnAlta" runat="server" Text="Crear" CssClass="btn btn-primary" OnClick="BtnAlta_Click" ValidationGroup="UsuarioForm" />
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Listado</h5></div>
                <div class="card-body p-0">
                    <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" />
                            <asp:BoundField DataField="Email" HeaderText="Email" />
                            <asp:BoundField DataField="Bloqueado" HeaderText="Bloqueado" />
                            <asp:BoundField DataField="UltimoAcceso" HeaderText="Ultimo acceso" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-warning" CommandName="Desbloquear" CommandArgument='<%# Eval("Id") %>' Text="Desbloquear" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger" CommandName="Baja" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin usuarios registrados.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
