<%@ Page Title="Incidencias" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Incidencias.aspx.cs" Inherits="CotizadorSeguros.GUI.Incidencias" ClaveTitulo="INCIDENCIAS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Incidencias" data-i18n="INCIDENCIAS_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Eventos graves detectados por el sistema y problemas reportados por los usuarios, hasta su resolución" data-i18n="INCIDENCIAS_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PnlFiltros" runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-body row g-2 align-items-end">
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlEstado" CssClass="form-label small" Text="Estado" data-i18n="COL_ESTADO" />
                <asp:DropDownList ID="DdlEstado" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlTipo" CssClass="form-label small" Text="Tipo" data-i18n="INCIDENCIAS_COL_TIPO" />
                <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlSeveridad" CssClass="form-label small" Text="Severidad" data-i18n="INCIDENCIAS_COL_SEVERIDAD" />
                <asp:DropDownList ID="DdlSeveridad" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtDesde" CssClass="form-label small" Text="Desde" data-i18n="SEGUSR_LBL_DESDE" />
                <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtHasta" CssClass="form-label small" Text="Hasta" data-i18n="SEGUSR_LBL_HASTA" />
                <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-2 d-flex gap-2">
                <asp:Button ID="BtnFiltrar" runat="server" CssClass="btn btn-sm btn-primary" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR"
                    CausesValidation="false" OnClick="BtnFiltrar_Click" />
                <asp:Button ID="BtnLimpiar" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Limpiar" data-i18n="BTN_LIMPIAR"
                    CausesValidation="false" OnClick="BtnLimpiar_Click" />
            </div>
        </div>
    </asp:Panel>

    <div class="card mb-3">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridIncidencias" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridIncidencias_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Numero" HeaderText="Número" AccessibleHeaderText="INCIDENCIAS_COL_NUMERO" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:BoundField DataField="FechaDeteccion" HeaderText="Detectada" AccessibleHeaderText="INCIDENCIAS_COL_DETECTADA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="INCIDENCIAS_COL_TIPO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TipoTexto(Eval("Tipo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Severidad" AccessibleHeaderText="INCIDENCIAS_COL_SEVERIDAD">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# SeveridadTexto(Eval("Severidad")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Título" AccessibleHeaderText="INCIDENCIAS_COL_TITULO" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion">
                        <ItemTemplate>
                            <asp:Literal runat="server" Mode="Encode" Text='<%# Titulo(Eval("Titulo")) %>' />
                            <asp:Label runat="server" CssClass="text-muted small" Visible='<%# (int)Eval("Ocurrencias") > 1 %>'
                                Text='<%# HttpUtility.HtmlEncode(T("INCIDENCIAS_LBL_OCURRENCIAS", Eval("Ocurrencias"))) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("Estado")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("Estado"))) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="NombreAsignadaA" HeaderText="Responsable" AccessibleHeaderText="INCIDENCIAS_COL_RESPONSABLE" HtmlEncode="true" />
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Ver" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Ver" data-i18n="INCIDENCIAS_BTN_VER" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay incidencias." data-i18n="INCIDENCIAS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Detalle ---------- --%>
    <asp:Panel ID="PnlDetalle" runat="server" Visible="false" CssClass="card">
        <div class="card-header"><asp:Label ID="LblDetalleTitulo" runat="server" CssClass="fw-semibold" /></div>
        <div class="card-body">
            <dl class="row small mb-3">
                <dt class="col-sm-3"><asp:Label runat="server" Text="Tipo" data-i18n="INCIDENCIAS_COL_TIPO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitTipo" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Origen" data-i18n="INCIDENCIAS_COL_ORIGEN" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitOrigen" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Reportada por" data-i18n="INCIDENCIAS_COL_REPORTADA" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitReportada" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Tiempo de resolución" data-i18n="INCIDENCIAS_COL_TIEMPO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitTiempo" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Descripción" data-i18n="INCIDENCIAS_COL_DESCRIPCION" /></dt>
                <dd class="col-sm-9 texto-preformateado"><asp:Literal ID="LitDescripcion" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Acciones tomadas" data-i18n="INCIDENCIAS_COL_ACCIONES" /></dt>
                <dd class="col-sm-9 texto-preformateado"><asp:Literal ID="LitAcciones" runat="server" Mode="Encode" /></dd>
            </dl>

            <div class="row g-3">
                <%-- Cambio de estado: el comentario es obligatorio --%>
                <asp:Panel ID="PnlCambioEstado" runat="server" CssClass="col-lg-6" DefaultButton="BtnCambiarEstado">
                    <h3 class="h6"><asp:Label runat="server" Text="Cambiar estado" data-i18n="INCIDENCIAS_TIT_ESTADO" /></h3>
                    <asp:Label runat="server" AssociatedControlID="DdlNuevoEstado" CssClass="form-label small" Text="Nuevo estado" data-i18n="INCIDENCIAS_LBL_NUEVO_ESTADO" />
                    <asp:DropDownList ID="DdlNuevoEstado" runat="server" CssClass="form-select form-select-sm mb-2" />
                    <asp:Label runat="server" AssociatedControlID="TxtComentario" CssClass="form-label small" Text="Comentario" data-i18n="INCIDENCIAS_LBL_COMENTARIO" />
                    <asp:TextBox ID="TxtComentario" runat="server" CssClass="form-control form-control-sm" TextMode="MultiLine" Rows="2" />
                    <asp:RequiredFieldValidator ID="RfvComentario" runat="server" ControlToValidate="TxtComentario" ValidationGroup="Estado"
                        ErrorMessage="El comentario es obligatorio." data-i18n="INCIDENCIAS_VAL_COMENTARIO" CssClass="text-danger small" Display="Dynamic" />
                    <asp:RegularExpressionValidator ID="RevComentario" runat="server" ControlToValidate="TxtComentario" ValidationGroup="Estado"
                        ValidationExpression="^[\s\S]{1,1000}$" ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
                    <asp:Label runat="server" AssociatedControlID="TxtAcciones" CssClass="form-label small mt-2" Text="Acciones tomadas (opcional)" data-i18n="INCIDENCIAS_LBL_ACCIONES" />
                    <asp:TextBox ID="TxtAcciones" runat="server" CssClass="form-control form-control-sm" TextMode="MultiLine" Rows="2" />
                    <asp:RegularExpressionValidator ID="RevAcciones" runat="server" ControlToValidate="TxtAcciones" ValidationGroup="Estado"
                        ValidationExpression="^[\s\S]{0,1000}$" ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
                    <asp:Button ID="BtnCambiarEstado" runat="server" CssClass="btn btn-sm btn-primary mt-2" Text="Cambiar estado" data-i18n="INCIDENCIAS_BTN_ESTADO"
                        ValidationGroup="Estado" OnClick="BtnCambiarEstado_Click" />
                </asp:Panel>

                <%-- Responsable --%>
                <asp:Panel ID="PnlAsignar" runat="server" CssClass="col-lg-6" DefaultButton="BtnAsignar">
                    <h3 class="h6"><asp:Label runat="server" Text="Responsable" data-i18n="INCIDENCIAS_COL_RESPONSABLE" /></h3>
                    <asp:Label runat="server" AssociatedControlID="DdlResponsable" CssClass="form-label small" Text="Asignar a" data-i18n="INCIDENCIAS_LBL_ASIGNAR" />
                    <asp:DropDownList ID="DdlResponsable" runat="server" CssClass="form-select form-select-sm mb-2" />
                    <asp:Button ID="BtnAsignar" runat="server" CssClass="btn btn-sm btn-outline-primary" Text="Asignar" data-i18n="INCIDENCIAS_BTN_ASIGNAR"
                        CausesValidation="false" OnClick="BtnAsignar_Click" />
                </asp:Panel>
            </div>

            <h3 class="h6 mt-4"><asp:Label runat="server" Text="Historial" data-i18n="INCIDENCIAS_TIT_HISTORIAL" /></h3>
            <div class="table-responsive">
                <asp:GridView ID="GridHistorial" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle mb-0 small">
                    <Columns>
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                        <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO" HtmlEncode="true" />
                        <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                            <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("EstadoNuevo")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("EstadoNuevo"))) %>' /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Comentario" HeaderText="Comentario" AccessibleHeaderText="INCIDENCIAS_LBL_COMENTARIO" HtmlEncode="true" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </asp:Panel>
</asp:Content>
