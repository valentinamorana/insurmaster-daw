<%@ Page Title="Clientes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Clientes.aspx.cs" Inherits="CotizadorSeguros.GUI.Clientes" ClaveTitulo="CLIENTES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <form runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfRenaper" runat="server" Value="" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><%: T("CLIENTES_TIT") %></h2>
            <small class="text-muted"><%: T("CLIENTES_SUB") %></small>
        </div>
        <div class="d-flex gap-2">
            <asp:Button ID="BtnExportar" runat="server" Text="Exportar XML" data-i18n="CLIENTES_BTN_EXPORTAR" CssClass="btn btn-outline-secondary"
                CausesValidation="false" OnClick="BtnExportar_Click" />
            <button type="button" class="btn btn-outline-secondary" data-bs-toggle="modal" data-bs-target="#modalImportar"><%: T("CLIENTES_BTN_IMPORTAR") %></button>
            <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo cliente" data-i18n="CLIENTES_BTN_NUEVO" CssClass="btn btn-primary"
                CausesValidation="false" OnClick="BtnNuevo_Click" />
        </div>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-md-6">
                    <label class="form-label small mb-1" for="<%= TxtBuscar.ClientID %>"><%: T("LBL_BUSCAR") %></label>
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Apellido, nombre, DNI o email" data-i18n-placeholder="CLIENTES_PH_BUSCAR" />
                </div>
                <div class="col-md-3">
                    <label class="form-label small mb-1" for="<%= DdlFiltroValidado.ClientID %>"><%: T("CLIENTES_LBL_FILTRO_VALIDADO") %></label>
                    <asp:DropDownList ID="DdlFiltroValidado" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Todos" data-i18n="LBL_TODOS" />
                        <asp:ListItem Value="1" Text="Sí" data-i18n="LBL_SI" />
                        <asp:ListItem Value="0" Text="No" data-i18n="LBL_NO" />
                    </asp:DropDownList>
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
<asp:GridView ID="GridClientes" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover align-middle mb-0"
                              DataKeyNames="Id" OnRowCommand="GridClientes_RowCommand"
                              AllowPaging="true" PageSize="15" OnPageIndexChanging="GridClientes_PageIndexChanging"
                              AllowSorting="true" OnSorting="GridClientes_Sorting"
                              PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                    <Columns>
                        <asp:BoundField DataField="Dni" HeaderText="DNI" AccessibleHeaderText="CLIENTES_COL_DNI" SortExpression="Dni" />
                        <asp:BoundField DataField="NombreCompleto" HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE" SortExpression="Nombre" />
                        <asp:BoundField DataField="Edad" HeaderText="Edad" AccessibleHeaderText="CLIENTES_COL_EDAD" SortExpression="Edad" />
                        <asp:BoundField DataField="Email" HeaderText="Email" AccessibleHeaderText="CLIENTES_COL_EMAIL" SortExpression="Email" />
                        <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="CLIENTES_COL_ACCIONES">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="EditarCliente" CausesValidation="false"
                                    CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                                <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-secondary"
                                    NavigateUrl='<%# "Vehiculos.aspx?cliente=" + Eval("Id") %>' Text="Vehiculos" data-i18n="CLIENTES_BTN_VEHICULOS" />
                                <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="EliminarCliente" CausesValidation="false"
                                    CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                    OnClientClick='<%# ConfirmarBaja(Eval("NombreCompleto")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="p-3 text-muted"><%# T("CLIENTES_VACIO") %></div></EmptyDataTemplate>
                </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalCliente" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloModal" runat="server" data-i18n="CLIENTES_TIT_NUEVO">Nuevo cliente</h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <div class="row g-3">
                        <div class="col-md-6"><label class="form-label" for="<%= TxtDni.ClientID %>"><%: T("CLIENTES_COL_DNI") %></label>
                            <div class="input-group">
                                <asp:TextBox ID="TxtDni" runat="server" CssClass="form-control" />
                                <asp:Button ID="BtnRenaper" runat="server" Text="Consultar RENAPER" data-i18n="CLIENTES_BTN_RENAPER"
                                    CssClass="btn btn-outline-secondary" CausesValidation="false"
                                    OnClick="BtnRenaper_Click" />
                            </div>
                            <asp:RequiredFieldValidator ID="RfvDni" runat="server" ControlToValidate="TxtDni"
                                ErrorMessage="DNI requerido" data-i18n="CLIENTES_VAL_DNI" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevDni" runat="server" ControlToValidate="TxtDni"
                                ValidationExpression="^\d{8,10}$"
                                ErrorMessage="DNI inválido" data-i18n="CLIENTES_VAL_DNI_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:Label ID="LblRenaper" runat="server" CssClass="small" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtNombre.ClientID %>"><%: T("COL_NOMBRE") %></label>
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Nombre requerido" data-i18n="CLIENTES_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevNombre" runat="server" ControlToValidate="TxtNombre"
                                ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                                ErrorMessage="Nombre inválido" data-i18n="CLIENTES_VAL_NOMBRE_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtApellido.ClientID %>"><%: T("CLIENTES_LBL_APELLIDO") %></label>
                            <asp:TextBox ID="TxtApellido" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator ID="RfvApellido" runat="server" ControlToValidate="TxtApellido"
                                ErrorMessage="Apellido requerido" data-i18n="CLIENTES_VAL_APELLIDO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:RegularExpressionValidator ID="RevApellido" runat="server" ControlToValidate="TxtApellido"
                                ValidationExpression="^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"
                                ErrorMessage="Apellido inválido" data-i18n="CLIENTES_VAL_APELLIDO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtFechaNac.ClientID %>"><%: T("CLIENTES_LBL_FECHA_NAC") %></label>
                            <asp:TextBox ID="TxtFechaNac" runat="server" CssClass="form-control" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                            <asp:RequiredFieldValidator ID="RfvFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                                ErrorMessage="Fecha requerida" data-i18n="CLIENTES_VAL_FECHA_NAC" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                            <asp:CustomValidator ID="CvalFechaNac" runat="server" ControlToValidate="TxtFechaNac"
                                OnServerValidate="CvalFechaNac_ServerValidate"
                                ErrorMessage="Edad entre 18 y 120 años" data-i18n="CLIENTES_VAL_EDAD" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtEmail.ClientID %>"><%: T("CLIENTES_COL_EMAIL") %></label>
                            <asp:TextBox ID="TxtEmail" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevEmail" runat="server" ControlToValidate="TxtEmail"
                                ValidationExpression="^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"
                                ErrorMessage="Email inválido" data-i18n="CLIENTES_VAL_EMAIL_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtTelefono.ClientID %>"><%: T("CLIENTES_LBL_TELEFONO") %></label>
                            <asp:TextBox ID="TxtTelefono" runat="server" CssClass="form-control" />
                            <asp:RegularExpressionValidator ID="RevTelefono" runat="server" ControlToValidate="TxtTelefono"
                                ValidationExpression="^[0-9+\-\s()]{6,20}$"
                                ErrorMessage="Teléfono inválido" data-i18n="CLIENTES_VAL_TELEFONO_FORMATO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtDireccion.ClientID %>"><%: T("CLIENTES_LBL_DIRECCION") %></label>
                            <asp:TextBox ID="TxtDireccion" runat="server" CssClass="form-control" /></div>
                        <div class="col-md-6"><label class="form-label" for="<%= DdlCp.ClientID %>"><%: T("CLIENTES_LBL_ZONA") %></label>
                            <asp:DropDownList ID="DdlCp" runat="server" CssClass="form-select" />
                            <asp:RequiredFieldValidator ID="RfvCp" runat="server" ControlToValidate="DdlCp"
                                InitialValue="" ErrorMessage="Seleccione una zona" data-i18n="CLIENTES_LBL_SELECCIONE_ZONA" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="col-md-6"><label class="form-label" for="<%= TxtSiniestros.ClientID %>"><%: T("CLIENTES_LBL_SINIESTROS") %></label>
                            <asp:TextBox ID="TxtSiniestros" runat="server" CssClass="form-control" Text="0" />
                            <asp:RangeValidator ID="RvSiniestros" runat="server" ControlToValidate="TxtSiniestros"
                                MinimumValue="0" MaximumValue="100" Type="Integer"
                                ErrorMessage="Entre 0 y 100" data-i18n="CLIENTES_VAL_SINIESTROS" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="CliForm" />
                        </div>
                        <div class="form-check mb-2">
                            <asp:CheckBox ID="ChkAntecedentes" runat="server" />
                            <label class="form-check-label" for="<%= ChkAntecedentes.ClientID %>"><%: T("CLIENTES_LBL_ANTECEDENTES") %></label>
                        </div>
                        <div class="col-md-6 form-check">
                            <asp:CheckBox ID="ChkAprobacionEspecial" runat="server" />
                            <label class="form-check-label" for="<%= ChkAprobacionEspecial.ClientID %>"><%: T("CLIENTES_LBL_APROBACION") %></label>
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear cliente" data-i18n="CLIENTES_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="CliForm" />
                </div>
            </div>
        </div>
    </div>

    <%-- ---------- Importacion XML ---------- --%>
    <div class="modal fade" id="modalImportar" tabindex="-1" aria-labelledby="tituloImportar" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title" id="tituloImportar"><%: T("CLIENTES_TIT_IMPORTAR") %></h2>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label='<%: T("BTN_CERRAR") %>'></button>
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorImportar" runat="server" Visible="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <label class="form-label" for="<%= FileXml.ClientID %>"><%: T("CLIENTES_LBL_ARCHIVO_XML") %></label>
                    <asp:FileUpload ID="FileXml" runat="server" CssClass="form-control" accept=".xml" />
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal"><%: T("BTN_CANCELAR") %></button>
                    <asp:Button ID="BtnImportar" runat="server" Text="Importar" data-i18n="CLIENTES_BTN_CONFIRMAR_IMPORTAR" CssClass="btn btn-primary"
                        CausesValidation="false" OnClick="BtnImportar_Click" />
                </div>
            </div>
        </div>
    </div>
    </form>
</asp:Content>
