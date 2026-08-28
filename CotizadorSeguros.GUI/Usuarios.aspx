<%@ Page Title="Usuarios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Usuarios.aspx.cs" Inherits="CotizadorSeguros.GUI.Usuarios" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0">Usuarios</h2>
            <small class="text-muted">Acceso al sistema y permisos asignados</small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo usuario" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Usuario">
                        <ItemTemplate>
                            <div class="fw-semibold"><%# Eval("NombreUsuario") %></div>
                            <small class="text-muted"><%# Eval("Email") %></small>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Asignaciones">
                        <ItemTemplate><%# ChipsAsignaciones(Eval("Componentes")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado">
                        <ItemTemplate>
                            <span class='<%# (bool)Eval("Bloqueado") ? "badge bg-danger" : "badge bg-success-subtle text-success-emphasis border border-success-subtle" %>'>
                                <%# (bool)Eval("Bloqueado") ? "Bloqueado" : "Activo" %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-warning" CommandName="Desbloquear" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Desbloquear"
                                Visible='<%# (bool)Eval("Bloqueado") %>' />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                OnClientClick='<%# ConfirmarBaja(Eval("NombreUsuario")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted">Todavía no hay usuarios.</div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalUsuario" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="tituloModal" runat="server">Nuevo usuario</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtUsuario.ClientID %>">Nombre de usuario</label>
                            <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" placeholder="jperez" />
                            <asp:RequiredFieldValidator ID="RfvUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ErrorMessage="Ingresá un usuario" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ValidationExpression="^[a-zA-Z0-9._-]{3,50}$"
                                ErrorMessage="Entre 3 y 50 caracteres, sin espacios" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtEmail.ClientID %>">Email</label>
                            <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" TextMode="Email" placeholder="jperez@insurmaster.com" />
                            <asp:RequiredFieldValidator ID="RfvEmail" runat="server" ControlToValidate="TxtEmail"
                                ErrorMessage="Ingresá un email" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                                ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Email inválido" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtContrasena.ClientID %>">Contraseña</label>
                            <asp:TextBox ID="TxtContrasena" runat="server" CssClass="form-control" TextMode="Password" />
                            <span class="form-text" id="ayudaContrasena" runat="server">Mínimo 8, con mayúscula, minúscula, número y símbolo.</span>
                            <asp:CustomValidator ID="CvContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidateEmptyText="true" OnServerValidate="CvContrasena_Validate"
                                ErrorMessage="Ingresá una contraseña" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$"
                                ErrorMessage="No cumple la política de contraseñas" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                    </div>

                    <hr class="my-3" />

                    <div class="row g-4">
                        <div class="col-md-6">
                            <h6 class="text-uppercase text-muted small fw-semibold">Familias</h6>
                            <div class="border rounded p-2" style="max-height: 200px; overflow-y: auto;">
                                <asp:CheckBoxList ID="ChkFamilias" runat="server" CssClass="mb-0" />
                            </div>
                        </div>
                        <div class="col-md-6">
                            <h6 class="text-uppercase text-muted small fw-semibold">Patentes sueltas</h6>
                            <div class="border rounded p-2" style="max-height: 200px; overflow-y: auto;">
                                <asp:CheckBoxList ID="ChkPatentes" runat="server" CssClass="mb-0" />
                            </div>
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal">Cancelar</button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear usuario" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="UsuarioForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
