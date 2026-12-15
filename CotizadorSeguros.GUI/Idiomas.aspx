<%@ Page Title="Idiomas" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Idiomas.aspx.cs" Inherits="CotizadorSeguros.GUI.Idiomas" ClaveTitulo="IDIOMAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfIdiomaSel" runat="server" Value="0" />
    <asp:HiddenField ID="HfTraduccionId" runat="server" Value="0" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Idiomas" data-i18n="IDIOMAS_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Idiomas disponibles y textos de cada pantalla" data-i18n="IDIOMAS_SUB" /></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo idioma" data-i18n="IDIOMAS_BTN_NUEVO" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <%-- ---------- Idiomas ---------- --%>
    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridIdiomas" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridIdiomas_RowCommand" OnRowDataBound="GridIdiomas_RowDataBound">
                <Columns>
                    <asp:TemplateField HeaderText="Código" AccessibleHeaderText="COL_CODIGO">
                        <ItemTemplate><code><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Codigo") %>' /></code></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Nombre" AccessibleHeaderText="COL_NOMBRE">
                        <ItemTemplate>
                            <asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Nombre") %>' />
                            <asp:Label runat="server" CssClass="badge bg-primary ms-1" Text="Defecto" data-i18n="IDIOMAS_LBL_DEFECTO"
                                Visible='<%# (bool)Eval("EsDefecto") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Traducciones" AccessibleHeaderText="IDIOMAS_COL_TRADUCCIONES">
                        <ItemTemplate>
                            <asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Total") %>' />
                            <asp:Label runat="server" CssClass="badge bg-warning text-dark ms-1" data-i18n="IDIOMAS_LBL_PENDIENTES"
                                data-i18n-arg='<%# Eval("Pendientes") %>' Text='<%# HttpUtility.HtmlEncode(T("IDIOMAS_LBL_PENDIENTES", Eval("Pendientes"))) %>'
                                Visible='<%# (int)Eval("Pendientes") > 0 %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate>
                            <asp:Label runat="server" CssClass="badge bg-success" Text="Activo" data-i18n="LBL_ACTIVO" Visible='<%# (bool)Eval("Activo") %>' />
                            <asp:Label runat="server" CssClass="badge bg-secondary" Text="Inactivo" data-i18n="LBL_INACTIVO" Visible='<%# !(bool)Eval("Activo") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end text-nowrap">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Seleccionar" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Traducciones" data-i18n="IDIOMAS_BTN_TRADUCCIONES" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Defecto" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Usar por defecto" data-i18n="IDIOMAS_BTN_DEFECTO"
                                Visible='<%# !(bool)Eval("EsDefecto") && (bool)Eval("Activo") %>' />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Baja" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                Visible='<%# !(bool)Eval("EsDefecto") && (bool)Eval("Activo") %>'
                                OnClientClick='<%# ConfirmarBaja(Eval("Nombre")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="Todavía no hay idiomas." data-i18n="IDIOMAS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Traducciones del idioma seleccionado ---------- --%>
    <asp:Panel ID="PanelTraducciones" runat="server" Visible="false" CssClass="card" DefaultButton="BtnBuscar">
        <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
            <h3 class="h5 mb-0"><asp:Label ID="tituloTraducciones" runat="server" ClientIDMode="Static" Text="Traducciones" data-i18n="IDIOMAS_TIT_TRADUCCIONES" /></h3>
            <asp:Button ID="BtnNuevaTraduccion" runat="server" Text="Nueva traducción" data-i18n="IDIOMAS_BTN_NUEVA_TRAD"
                CssClass="btn btn-sm btn-primary" CausesValidation="false" OnClick="BtnNuevaTraduccion_Click" />
        </div>
        <div class="card-body border-bottom">
            <div class="row g-2 align-items-end">
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="DdlModulo" CssClass="form-label small mb-1" Text="Módulo" data-i18n="IDIOMAS_LBL_MODULO" />
                    <asp:DropDownList ID="DdlModulo" runat="server" CssClass="form-select form-select-sm" />
                </div>
                <div class="col-md-5">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="IDIOMAS_LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Clave o texto" data-i18n-placeholder="IDIOMAS_PH_BUSCAR" />
                </div>
                <div class="col-md-4 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridTraducciones" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridTraducciones_RowCommand"
                AllowPaging="true" PageSize="20" OnPageIndexChanging="GridTraducciones_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:TemplateField HeaderText="Clave" AccessibleHeaderText="IDIOMAS_COL_CLAVE">
                        <ItemTemplate><code><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Clave") %>' /></code></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Texto" AccessibleHeaderText="IDIOMAS_COL_TEXTO">
                        <ItemTemplate>
                            <asp:Literal runat="server" Mode="Encode" Text='<%# (string)Eval("Texto") %>' />
                            <asp:Label runat="server" CssClass="badge bg-warning text-dark ms-1" Text="Pendiente" data-i18n="IDIOMAS_LBL_PENDIENTE"
                                Visible='<%# (bool)Eval("Pendiente") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Modulo" HeaderText="Módulo" AccessibleHeaderText="IDIOMAS_LBL_MODULO" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end text-nowrap">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="Editar" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Eliminar" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Eliminar" data-i18n="BTN_ELIMINAR"
                                OnClientClick='<%# ConfirmarEliminar(Eval("Clave")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay traducciones para mostrar." data-i18n="IDIOMAS_TRAD_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </asp:Panel>

    <%-- ---------- Alta y edicion de idioma ---------- --%>
    <div class="modal fade" id="modalIdioma" tabindex="-1" aria-labelledby="tituloModalIdioma" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModalIdioma" runat="server" ClientIDMode="Static" Text="Nuevo idioma" data-i18n="IDIOMAS_TIT_NUEVO" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-4">
                            <asp:Label runat="server" AssociatedControlID="TxtCodigo" CssClass="form-label" Text="Código" data-i18n="COL_CODIGO" />
                            <asp:TextBox ID="TxtCodigo" runat="server" CssClass="form-control text-lowercase" placeholder="en" MaxLength="5" />
                            <asp:RequiredFieldValidator ID="RfvCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ErrorMessage="Ingresá un código" data-i18n="IDIOMAS_VAL_CODIGO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="IdiomaForm" />
                            <asp:RegularExpressionValidator ID="RevCodigo" runat="server" ControlToValidate="TxtCodigo"
                                ValidationExpression="^[a-zA-Z]{2}(-[a-zA-Z]{2})?$"
                                ErrorMessage="Dos letras, o dos-dos: por ejemplo en o pt-br" data-i18n="IDIOMAS_VAL_CODIGO_FORMATO"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="IdiomaForm" />
                        </div>
                        <div class="col-md-8">
                            <asp:Label runat="server" AssociatedControlID="TxtNombre" CssClass="form-label" Text="Nombre" data-i18n="COL_NOMBRE" />
                            <asp:TextBox ID="TxtNombre" runat="server" CssClass="form-control" placeholder="English" MaxLength="50" />
                            <asp:RequiredFieldValidator ID="RfvNombre" runat="server" ControlToValidate="TxtNombre"
                                ErrorMessage="Ingresá un nombre" data-i18n="IDIOMAS_VAL_NOMBRE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="IdiomaForm" />
                        </div>
                        <div class="col-md-6">
                            <asp:CheckBox ID="ChkDefecto" runat="server" CssClass="form-check form-switch" Text="Idioma por defecto" data-i18n="IDIOMAS_CHK_DEFECTO" />
                        </div>
                        <div class="col-md-6">
                            <asp:CheckBox ID="ChkActivo" runat="server" CssClass="form-check form-switch" Text="Activo" data-i18n="LBL_ACTIVO" Checked="true" />
                        </div>
                    </div>
                    <div class="form-text mt-3"><asp:Label runat="server" Text="Al crear un idioma se copian todos los textos del idioma por defecto marcados con * para que los completes." data-i18n="IDIOMAS_AYUDA_COPIA" /></div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear idioma" data-i18n="IDIOMAS_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="IdiomaForm" />
                </div>
            </div>
        </div>
    </div>

    <%-- ---------- Alta y edicion de traduccion ---------- --%>
    <div class="modal fade" id="modalTraduccion" tabindex="-1" aria-labelledby="tituloModalTraduccion" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-lg">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModalTraduccion" runat="server" ClientIDMode="Static" Text="Nueva traducción" data-i18n="IDIOMAS_TIT_NUEVA_TRAD" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModalTraduccion" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>

                    <div class="row g-3">
                        <div class="col-md-8">
                            <asp:Label runat="server" AssociatedControlID="TxtClave" CssClass="form-label" Text="Clave" data-i18n="IDIOMAS_COL_CLAVE" />
                            <asp:TextBox ID="TxtClave" runat="server" CssClass="form-control text-uppercase" placeholder="CLIENTES_BTN_NUEVO" MaxLength="100" />
                            <asp:RequiredFieldValidator ID="RfvClave" runat="server" ControlToValidate="TxtClave"
                                ErrorMessage="Ingresá una clave" data-i18n="IDIOMAS_VAL_CLAVE" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="TraduccionForm" />
                            <asp:RegularExpressionValidator ID="RevClave" runat="server" ControlToValidate="TxtClave"
                                ValidationExpression="^[A-Za-z0-9_-]{2,100}$"
                                ErrorMessage="Letras, números, guión o guión bajo" data-i18n="IDIOMAS_VAL_CLAVE_FORMATO"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="TraduccionForm" />
                        </div>
                        <div class="col-md-4">
                            <asp:Label runat="server" AssociatedControlID="TxtModulo" CssClass="form-label" Text="Módulo" data-i18n="IDIOMAS_LBL_MODULO" />
                            <asp:TextBox ID="TxtModulo" runat="server" CssClass="form-control text-uppercase" placeholder="CLIENTES" MaxLength="50" list="listaModulos" />
                            <datalist id="listaModulos">
                                <asp:Repeater ID="RptModulos" runat="server" EnableViewState="false"><ItemTemplate><option value="<%#: Container.DataItem %>"></option></ItemTemplate></asp:Repeater>
                            </datalist>
                        </div>
                        <div class="col-12">
                            <asp:Label runat="server" AssociatedControlID="TxtTexto" CssClass="form-label" Text="Texto" data-i18n="IDIOMAS_COL_TEXTO" />
                            <asp:TextBox ID="TxtTexto" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="500" />
                            <asp:RequiredFieldValidator ID="RfvTexto" runat="server" ControlToValidate="TxtTexto"
                                ErrorMessage="Ingresá el texto" data-i18n="IDIOMAS_VAL_TEXTO" CssClass="text-danger small" Display="Dynamic"
                                ValidationGroup="TraduccionForm" />
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardarTraduccion" runat="server" Text="Crear traducción" data-i18n="IDIOMAS_BTN_CREAR_TRAD" CssClass="btn btn-primary"
                        OnClick="BtnGuardarTraduccion_Click" ValidationGroup="TraduccionForm" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
