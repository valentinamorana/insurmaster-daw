<%@ Page Title="Usuarios" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Usuarios.aspx.cs" Inherits="CotizadorSeguros.GUI.Usuarios" ClaveTitulo="USUARIOS_TIT" %>
<%@ Register Src="~/CambiosRegistro.ascx" TagPrefix="im" TagName="CambiosRegistro" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfVersion" runat="server" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Usuarios" data-i18n="USUARIOS_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Acceso al sistema y permisos asignados" data-i18n="USUARIOS_SUB" /></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo usuario" data-i18n="USUARIOS_BTN_NUEVO" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Usuario o email" data-i18n-placeholder="USUARIOS_PH_BUSCAR" />
                </div>
                <div class="col-md-2">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroEstado" CssClass="form-label small mb-1" Text="Estado" data-i18n="COL_ESTADO" />
                    <asp:DropDownList ID="DdlFiltroEstado" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="A" Text="Activo" data-i18n="LBL_ACTIVO" />
                        <asp:ListItem Value="B" Text="Bloqueado" data-i18n="USUARIOS_LBL_BLOQUEADO" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlFiltroFamilia" CssClass="form-label small mb-1" Text="Familia asignada" data-i18n="USUARIOS_LBL_FILTRO_FAMILIA" />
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
                AllowSorting="true" OnSorting="Grid_Sorting"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO" SortExpression="Usuario">
                        <ItemTemplate>
                            <div class="fw-semibold"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("NombreUsuario") %>' /></div>
                            <small class="text-muted"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Email") %>' /></small>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Asignaciones" AccessibleHeaderText="USUARIOS_COL_ASIGNACIONES">
                        <ItemTemplate>
                            <%-- Familia y patente suelta se ven distinto: son las dos formas de colgar a un usuario del arbol. --%>
                            <asp:Repeater runat="server" DataSource='<%# Eval("Componentes") %>'>
                                <ItemTemplate><asp:Label runat="server"
                                    CssClass='<%# (bool)Eval("EsFamilia") ? "etiqueta etiqueta--acento me-1 mb-1" : "etiqueta me-1 mb-1" %>'
                                    Text='<%# TextoChip(Container.DataItem) %>' /></ItemTemplate>
                            </asp:Repeater>
                            <asp:Label runat="server" CssClass="text-muted small" Text="Sin asignar" data-i18n="USUARIOS_LBL_SIN_ASIGNAR"
                                Visible='<%# SinAsignaciones(Eval("Componentes")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO" SortExpression="Estado">
                        <ItemTemplate>
                            <asp:Label runat="server"
                                CssClass='<%# CssUsuario(Eval("Bloqueado")) %>'
                                Text='<%# HttpUtility.HtmlEncode((bool)Eval("Bloqueado") ? T("USUARIOS_LBL_BLOQUEADO") : T("LBL_ACTIVO")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="UltimoAcceso" HeaderText="Último acceso" AccessibleHeaderText="USUARIOS_COL_ULTIMO_ACCESO" DataFormatString="{0:g}" SortExpression="UltimoAcceso" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger icono icono-desbloquear" CommandName="Desbloquear" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Desbloquear" data-i18n="USUARIOS_BTN_DESBLOQUEAR"
                                OnClientClick='<%# ConfirmarDesbloqueo(Eval("NombreUsuario")) %>'
                                Visible='<%# (bool)Eval("Bloqueado") %>' />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                OnClientClick='<%# ConfirmarBaja(Eval("NombreUsuario")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no hay usuarios." data-i18n="USUARIOS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalUsuario" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModal" runat="server" ClientIDMode="Static" Text="Nuevo usuario" data-i18n="USUARIOS_TIT_NUEVO" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <%-- Pestanas solo al editar: un alta todavia no tiene historial (M-05) --%>
                    <asp:PlaceHolder ID="PhPestanas" runat="server" Visible="false">
                        <ul class="nav nav-tabs mb-3" role="tablist">
                            <li class="nav-item" role="presentation"><asp:HyperLink runat="server" NavigateUrl="#panelDatos" CssClass="nav-link active" data-bs-toggle="tab" role="tab" aria-controls="panelDatos" aria-selected="true" Text="Datos" data-i18n="CAMBIOS_PESTANA_DATOS" /></li>
                            <li class="nav-item" role="presentation"><asp:HyperLink runat="server" NavigateUrl="#panelCambios" CssClass="nav-link" data-bs-toggle="tab" role="tab" aria-controls="panelCambios" aria-selected="false" Text="Historial de cambios" data-i18n="CAMBIOS_TIT" /></li>
                        </ul>
                    </asp:PlaceHolder>
                    <div class="tab-content">
                    <div class="tab-pane show active" id="panelDatos">
                    <div class="row g-3">
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtUsuario" CssClass="form-label" Text="Nombre de usuario" data-i18n="USUARIOS_LBL_USUARIO" />
                            <asp:TextBox ID="TxtUsuario" runat="server" MaxLength="50" CssClass="form-control" placeholder="jperez" />
                            <asp:RequiredFieldValidator ID="RfvUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ErrorMessage="Ingresá un usuario" data-i18n="USUARIOS_VAL_USUARIO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevUsuario" runat="server" ControlToValidate="TxtUsuario"
                                ValidationExpression="^(?=.*[a-zA-Z0-9])[a-zA-Z0-9._-]{3,50}$"
                                ErrorMessage="Entre 3 y 50 caracteres, sin espacios" data-i18n="USUARIOS_VAL_USUARIO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtEmail" CssClass="form-label" Text="Email" data-i18n="USUARIOS_LBL_EMAIL" />
                            <asp:TextBox ID="TxtEmail" runat="server" MaxLength="150" CssClass="form-control" TextMode="Email" placeholder="jperez@insurmaster.com" />
                            <asp:RequiredFieldValidator ID="RfvEmail" runat="server" ControlToValidate="TxtEmail"
                                ErrorMessage="Ingresá un email" data-i18n="USUARIOS_VAL_EMAIL" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                                ValidationExpression="^(?!.*\.\.)[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Email inválido" data-i18n="USUARIOS_VAL_EMAIL_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                        <div class="col-md-6">
                            <asp:Label runat="server" AssociatedControlID="TxtContrasena" CssClass="form-label" Text="Contraseña" data-i18n="USUARIOS_LBL_CONTRASENA" />
                            <asp:TextBox ID="TxtContrasena" runat="server" CssClass="form-control" TextMode="Password" />
                            <asp:Label ID="ayudaContrasena" runat="server" CssClass="form-text" Text="Mínimo 8, con mayúscula, minúscula, número y símbolo." data-i18n="USUARIOS_LBL_AYUDA_CONTRASENA" />
                            <asp:Label runat="server" CssClass="form-text d-block" Text="Si le ponés o le cambiás la contraseña a otro usuario, la va a tener que cambiar en su próximo ingreso." data-i18n="USUARIOS_LBL_AYUDA_CAMBIO_OBLIGATORIO" />
                            <asp:CustomValidator ID="CvContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidateEmptyText="true" OnServerValidate="CvContrasena_Validate"
                                ErrorMessage="Ingresá una contraseña" data-i18n="USUARIOS_VAL_CONTRASENA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                            <asp:RegularExpressionValidator ID="RevContrasena" runat="server" ControlToValidate="TxtContrasena"
                                ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).{8,}$"
                                ErrorMessage="No cumple la política de contraseñas" data-i18n="USUARIOS_VAL_CONTRASENA_POLITICA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="UsuarioForm" />
                        </div>
                    </div>

                    <hr class="my-3" />

                    <div class="row g-4">
                        <div class="col-12">
                            <h3 class="h6 text-uppercase text-muted small fw-semibold"><asp:Label runat="server" Text="Familias" data-i18n="MENU_FAMILIAS" /></h3>
                            <div class="border rounded p-2" style="max-height: 200px; overflow-y: auto;">
                                <asp:CheckBoxList ID="ChkFamilias" runat="server" CssClass="lista-checks mb-0" />
                            </div>
                        </div>
                    </div>
                    </div>
                    <div class="tab-pane" id="panelCambios"><im:CambiosRegistro ID="Cambios" runat="server" /></div>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-outline-secondary" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear usuario" data-i18n="USUARIOS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="UsuarioForm" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
