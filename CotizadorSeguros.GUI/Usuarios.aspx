<%@ Page Title="Usuarios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Usuarios.aspx.cs" Inherits="CotizadorSeguros.GUI.Usuarios" ClaveTitulo="USUARIOS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("USUARIOS_TIT") %></h2>
            <small class="text-muted"><%: T("USUARIOS_SUB") %></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo usuario" data-i18n="USUARIOS_BTN_NUEVO" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-4">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Usuario o email" data-i18n-placeholder="USUARIOS_PH_BUSCAR" />
                </div>
                <div class="col-md-2">
                    <label class="form-label small mb-1" for="<%= DdlFiltroEstado.ClientID %>"><%: T("COL_ESTADO") %></label>
                    <asp:DropDownList ID="DdlFiltroEstado" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="A" Text="Activo" data-i18n="LBL_ACTIVO" />
                        <asp:ListItem Value="B" Text="Bloqueado" data-i18n="USUARIOS_LBL_BLOQUEADO" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroFamilia.ClientID %>"><%: T("USUARIOS_LBL_FILTRO_FAMILIA") %></label>
                    <asp:DropDownList ID="DdlFiltroFamilia" runat="server" CssClass="form-select form-select-sm" />
                </div>
                <div class="col-md-3 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-header text-end py-1"><small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small></div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="Grid_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO">
                        <ItemTemplate>
                            <div class="fw-semibold"><%#: Eval("NombreUsuario") %></div>
                            <small class="text-muted"><%#: Eval("Email") %></small>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Asignaciones" AccessibleHeaderText="USUARIOS_COL_ASIGNACIONES">
                        <ItemTemplate><%# ChipsAsignaciones(Eval("Componentes")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate>
                            <span class='<%# (bool)Eval("Bloqueado") ? "badge bg-danger" : "badge bg-success-subtle text-success-emphasis border border-success-subtle" %>'>
                                <%#: (bool)Eval("Bloqueado") ? T("USUARIOS_LBL_BLOQUEADO") : T("LBL_ACTIVO") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" AccessibleHeaderText="USUARIOS_COL_ULTIMO_ACCESO" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-warning" CommandName="Desbloquear" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Desbloquear" data-i18n="USUARIOS_BTN_DESBLOQUEAR"
                                Visible='<%# (bool)Eval("Bloqueado") %>' />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                OnClientClick='<%# ConfirmarBaja(Eval("NombreUsuario")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><%# T("USUARIOS_VACIO") %></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalUsuario" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="USUARIOS_TIT_NUEVO">Nuevo usuario</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtUsuario.ClientID %>"><%: T("USUARIOS_LBL_USUARIO") %></label>
                            <asp:TextBox ID="TxtUsuario" runat="server" CssClass="form-control" placeholder="jperez" />
                            <asp:RequiredFieldValidator ID="RfvUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ErrorMessage="Ingresá un usuario" data-i18n="USUARIOS_VAL_USUARIO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ValidationExpression="^[a-zA-Z0-9._-]{3,50}$"
                                ErrorMessage="Entre 3 y 50 caracteres, sin espacios" data-i18n="USUARIOS_VAL_USUARIO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtEmail.ClientID %>"><%: T("USUARIOS_LBL_EMAIL") %></label>
                            <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" TextMode="Email" placeholder="jperez@insurmaster.com" />
                            <asp:RequiredFieldValidator ID="RfvEmail" runat="server" ControlToValidate="TxtEmail"
                                ErrorMessage="Ingresá un email" data-i18n="USUARIOS_VAL_EMAIL" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                                ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Email inválido" data-i18n="USUARIOS_VAL_EMAIL_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label" for="<%= TxtContrasena.ClientID %>"><%: T("USUARIOS_LBL_CONTRASENA") %></label>
                            <asp:TextBox ID="TxtContrasena" runat="server" CssClass="form-control" TextMode="Password" />
                            <span class="form-text" id="ayudaContrasena" runat="server" data-i18n="USUARIOS_LBL_AYUDA_CONTRASENA">Mínimo 8, con mayúscula, minúscula, número y símbolo.</span>
                            <asp:CustomValidator ID="CvContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidateEmptyText="true" OnServerValidate="CvContrasena_Validate"
                                ErrorMessage="Ingresá una contraseña" data-i18n="USUARIOS_VAL_CONTRASENA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$"
                                ErrorMessage="No cumple la política de contraseñas" data-i18n="USUARIOS_VAL_CONTRASENA_POLITICA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                    </div>

                    <hr class="my-3" />

                    <div class="row g-4">
                        <div class="col-md-6">
                            <h3 class="h6 text-uppercase text-muted small fw-semibold"><%: T("MENU_FAMILIAS") %></h3>
                            <div class="border rounded p-2" style="max-height: 200px; overflow-y: auto;">
                                <asp:CheckBoxList ID="ChkFamilias" runat="server" CssClass="mb-0" />
                            </div>
                        </div>
                        <div class="col-md-6">
                            <h3 class="h6 text-uppercase text-muted small fw-semibold"><%: T("USUARIOS_LBL_PATENTES_SUELTAS") %></h3>
                            <div class="border rounded p-2" style="max-height: 200px; overflow-y: auto;">
                                <asp:CheckBoxList ID="ChkPatentes" runat="server" CssClass="mb-0" />
                            </div>
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear usuario" data-i18n="USUARIOS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="UsuarioForm" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
