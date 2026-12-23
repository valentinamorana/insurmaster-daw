<%@ Page Title="Siniestros" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Siniestros.aspx.cs" Inherits="CotizadorSeguros.GUI.Siniestros" ClaveTitulo="SINIESTROS_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfPolizaId" runat="server" Value="0" />

    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Siniestros" data-i18n="SINIESTROS_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Denuncias sobre las pólizas, su evaluación y su pago. Para denunciar uno, abrí la póliza y usá el botón Denunciar siniestro." data-i18n="SINIESTROS_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

    <%-- ---------- Denuncia (se llega desde el detalle de la poliza) ---------- --%>
    <asp:Panel ID="PnlDenuncia" runat="server" Visible="false" DefaultButton="BtnDenunciar" CssClass="card mb-3">
        <div class="card-header"><asp:Label ID="LblDenunciaTitulo" runat="server" CssClass="fw-semibold" /></div>
        <div class="card-body row g-3">
            <div class="col-md-6">
                <asp:Label runat="server" AssociatedControlID="DdlVehiculo" CssClass="form-label small" Text="Vehículo" data-i18n="SINIESTROS_LBL_VEHICULO" />
                <asp:DropDownList ID="DdlVehiculo" runat="server" CssClass="form-select form-select-sm" />
                <asp:RequiredFieldValidator ID="RfvVehiculo" runat="server" ControlToValidate="DdlVehiculo" InitialValue="" ValidationGroup="Denuncia"
                    ErrorMessage="Elegí el vehículo." data-i18n="SINIESTROS_VAL_VEHICULO" CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="col-md-6">
                <asp:Label runat="server" AssociatedControlID="DdlTipoDenuncia" CssClass="form-label small" Text="Tipo" data-i18n="SINIESTROS_COL_TIPO" />
                <asp:DropDownList ID="DdlTipoDenuncia" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-md-6">
                <asp:Label runat="server" AssociatedControlID="TxtFechaOcurrencia" CssClass="form-label small" Text="Fecha en que ocurrió" data-i18n="SINIESTROS_LBL_FECHA_OCURRENCIA" />
                <asp:TextBox ID="TxtFechaOcurrencia" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                <asp:RequiredFieldValidator ID="RfvFecha" runat="server" ControlToValidate="TxtFechaOcurrencia" ValidationGroup="Denuncia"
                    ErrorMessage="Fecha requerida" data-i18n="CLIENTES_VAL_FECHA_NAC" CssClass="text-danger small" Display="Dynamic" />
                <asp:CustomValidator ID="CvFecha" runat="server" ControlToValidate="TxtFechaOcurrencia" OnServerValidate="ValidarFecha" ValidationGroup="Denuncia"
                    ErrorMessage="Fecha inválida (aaaa/mm/dd)" data-i18n="SEGUSR_VAL_FECHA" CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="col-md-6">
                <asp:Label runat="server" AssociatedControlID="TxtMontoEstimado" CssClass="form-label small" Text="Monto estimado" data-i18n="SINIESTROS_COL_ESTIMADO" />
                <asp:TextBox ID="TxtMontoEstimado" runat="server" CssClass="form-control form-control-sm" MaxLength="15" inputmode="decimal" />
                <asp:RequiredFieldValidator ID="RfvMonto" runat="server" ControlToValidate="TxtMontoEstimado" ValidationGroup="Denuncia"
                    ErrorMessage="Ingresá el monto." data-i18n="SINIESTROS_VAL_MONTO" CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator ID="RevMonto" runat="server" ControlToValidate="TxtMontoEstimado" ValidationGroup="Denuncia"
                    ValidationExpression="^\s*[0-9]{1,10}([.,][0-9]{1,2})?\s*$" ErrorMessage="Número sin separador de miles y con hasta 2 decimales." data-i18n="SINIESTROS_VAL_MONTO_FORMATO" CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="col-12">
                <asp:Label runat="server" AssociatedControlID="TxtDescripcion" CssClass="form-label small" Text="Descripción" data-i18n="SINIESTROS_LBL_DESCRIPCION" />
                <asp:TextBox ID="TxtDescripcion" runat="server" CssClass="form-control form-control-sm" TextMode="MultiLine" Rows="3" />
                <asp:RequiredFieldValidator ID="RfvDescripcion" runat="server" ControlToValidate="TxtDescripcion" ValidationGroup="Denuncia"
                    ErrorMessage="Contá qué pasó." data-i18n="SINIESTROS_VAL_DESCRIPCION" CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator ID="RevDescripcion" runat="server" ControlToValidate="TxtDescripcion" ValidationGroup="Denuncia"
                    ValidationExpression="^[\s\S]{1,1000}$" ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
            </div>
            <div class="col-12 d-flex gap-2">
                <asp:Button ID="BtnDenunciar" runat="server" CssClass="btn btn-sm btn-primary" Text="Denunciar siniestro" data-i18n="SINIESTROS_BTN_DENUNCIAR"
                    ValidationGroup="Denuncia" OnClick="BtnDenunciar_Click" />
                <asp:HyperLink ID="LnkVolverPoliza" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Volver" data-i18n="BTN_VOLVER" />
            </div>
        </div>
    </asp:Panel>

    <%-- ---------- Filtros ---------- --%>
    <asp:Panel ID="PnlFiltros" runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-body row g-2 align-items-end">
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlEstado" CssClass="form-label small" Text="Estado" data-i18n="COL_ESTADO" />
                <asp:DropDownList ID="DdlEstado" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="DdlTipo" CssClass="form-label small" Text="Tipo" data-i18n="SINIESTROS_COL_TIPO" />
                <asp:DropDownList ID="DdlTipo" runat="server" CssClass="form-select form-select-sm" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtDesde" CssClass="form-label small" Text="Desde" data-i18n="SEGUSR_LBL_DESDE" />
                <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtHasta" CssClass="form-label small" Text="Hasta" data-i18n="SEGUSR_LBL_HASTA" />
                <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-2">
                <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small" Text="Número, cliente, póliza o patente" data-i18n="SINIESTROS_LBL_BUSCAR" />
                <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm" MaxLength="60" />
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
            <asp:GridView ID="GridSiniestros" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                DataKeyNames="Id" OnRowCommand="GridSiniestros_RowCommand"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="GridSiniestros_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="Numero" HeaderText="Número" AccessibleHeaderText="SINIESTROS_COL_NUMERO" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:BoundField DataField="FechaOcurrencia" HeaderText="Ocurrió" AccessibleHeaderText="SINIESTROS_COL_OCURRENCIA" DataFormatString="{0:d}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:BoundField DataField="NombreCliente" HeaderText="Cliente" AccessibleHeaderText="POLIZAS_COL_CLIENTE" HtmlEncode="true" />
                    <asp:BoundField DataField="NumeroPoliza" HeaderText="Póliza" AccessibleHeaderText="SINIESTROS_COL_POLIZA" HtmlEncode="true" NullDisplayText="-" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:BoundField DataField="PatenteVehiculo" HeaderText="Patente" AccessibleHeaderText="VEHICULOS_COL_PATENTE" HtmlEncode="true" NullDisplayText="-" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="SINIESTROS_COL_TIPO">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TipoTexto(Eval("Tipo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="MontoEstimado" HeaderText="Monto estimado" AccessibleHeaderText="SINIESTROS_COL_ESTIMADO" DataFormatString="{0:C2}" NullDisplayText="-" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                    <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                        <ItemTemplate>
                            <asp:Label runat="server" CssClass='<%# EstadoCss(Eval("Estado")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("Estado"))) %>' />
                            <asp:Label runat="server" CssClass="text-muted small" Visible='<%# (bool)Eval("EsHistorico") %>' Text="Histórico" data-i18n="SINIESTROS_LBL_HISTORICO" />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="" ItemStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Ver" CausesValidation="false"
                                CommandArgument='<%# Eval("Id") %>' Text="Ver" data-i18n="INCIDENCIAS_BTN_VER" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay siniestros." data-i18n="SINIESTROS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Detalle ---------- --%>
    <asp:Panel ID="PnlDetalle" runat="server" Visible="false" CssClass="card">
        <div class="card-header"><asp:Label ID="LblDetalleTitulo" runat="server" CssClass="fw-semibold" /></div>
        <div class="card-body">
            <dl class="row small mb-3">
                <dt class="col-sm-3"><asp:Label runat="server" Text="Cliente" data-i18n="POLIZAS_COL_CLIENTE" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitCliente" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Póliza" data-i18n="SINIESTROS_COL_POLIZA" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitPoliza" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Vehículo" data-i18n="SINIESTROS_LBL_VEHICULO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitVehiculo" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Tipo" data-i18n="SINIESTROS_COL_TIPO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitTipo" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Ocurrió" data-i18n="SINIESTROS_COL_OCURRENCIA" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitOcurrencia" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Denunciado" data-i18n="SINIESTROS_COL_DENUNCIA" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitDenuncia" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Monto estimado" data-i18n="SINIESTROS_COL_ESTIMADO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitEstimado" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Monto aprobado" data-i18n="SINIESTROS_COL_APROBADO" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitAprobado" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Descripción" data-i18n="SINIESTROS_LBL_DESCRIPCION" /></dt>
                <dd class="col-sm-9 texto-preformateado"><asp:Literal ID="LitDescripcion" runat="server" Mode="Encode" /></dd>
            </dl>

            <%-- Evaluacion, resolucion y pago: exige RESOLVER_SINIESTRO y un comentario --%>
            <asp:Panel ID="PnlResolver" runat="server" CssClass="col-lg-6">
                <h3 class="h6"><asp:Label runat="server" Text="Resolución" data-i18n="SINIESTROS_TIT_RESOLVER" /></h3>
                <asp:Panel ID="PnlMontoAprobado" runat="server">
                    <asp:Label runat="server" AssociatedControlID="TxtMontoAprobado" CssClass="form-label small" Text="Monto aprobado (solo para aprobar)" data-i18n="SINIESTROS_LBL_MONTO_APROBADO" />
                    <asp:TextBox ID="TxtMontoAprobado" runat="server" CssClass="form-control form-control-sm mb-2" MaxLength="15" inputmode="decimal" />
                    <asp:RegularExpressionValidator ID="RevAprobado" runat="server" ControlToValidate="TxtMontoAprobado" ValidationGroup="Resolver"
                        ValidationExpression="^\s*[0-9]{1,10}([.,][0-9]{1,2})?\s*$" ErrorMessage="Número sin separador de miles y con hasta 2 decimales." data-i18n="SINIESTROS_VAL_MONTO_FORMATO" CssClass="text-danger small" Display="Dynamic" />
                </asp:Panel>
                <asp:Label runat="server" AssociatedControlID="TxtComentario" CssClass="form-label small" Text="Comentario" data-i18n="SINIESTROS_LBL_COMENTARIO" />
                <asp:TextBox ID="TxtComentario" runat="server" CssClass="form-control form-control-sm" TextMode="MultiLine" Rows="2" />
                <asp:RequiredFieldValidator ID="RfvComentario" runat="server" ControlToValidate="TxtComentario" ValidationGroup="Resolver"
                    ErrorMessage="El comentario es obligatorio." data-i18n="INCIDENCIAS_VAL_COMENTARIO" CssClass="text-danger small" Display="Dynamic" />
                <asp:RegularExpressionValidator ID="RevComentario" runat="server" ControlToValidate="TxtComentario" ValidationGroup="Resolver"
                    ValidationExpression="^[\s\S]{1,1000}$" ErrorMessage="Hasta 1000 caracteres." data-i18n="REPORTE_VAL_LARGO" CssClass="text-danger small" Display="Dynamic" />
                <div class="d-flex gap-2 mt-2">
                    <asp:Button ID="BtnEvaluar" runat="server" CssClass="btn btn-sm btn-primary" Text="Pasar a evaluación" data-i18n="SINIESTROS_BTN_EVALUAR"
                        ValidationGroup="Resolver" CommandArgument="EnEvaluacion" OnCommand="CambiarEstado_Command" />
                    <asp:Button ID="BtnAprobar" runat="server" CssClass="btn btn-sm btn-primary" Text="Aprobar" data-i18n="SINIESTROS_BTN_APROBAR"
                        ValidationGroup="Resolver" CommandArgument="Aprobado" OnCommand="CambiarEstado_Command" />
                    <asp:Button ID="BtnRechazar" runat="server" CssClass="btn btn-sm btn-outline-danger" Text="Rechazar" data-i18n="SINIESTROS_BTN_RECHAZAR"
                        ValidationGroup="Resolver" CommandArgument="Rechazado" OnCommand="CambiarEstado_Command" />
                    <asp:Button ID="BtnPagar" runat="server" CssClass="btn btn-sm btn-primary" Text="Registrar pago" data-i18n="SINIESTROS_BTN_PAGAR"
                        ValidationGroup="Resolver" CommandArgument="Pagado" OnCommand="CambiarEstado_Command" />
                </div>
            </asp:Panel>

            <h3 class="h6 mt-4"><asp:Label runat="server" Text="Historial" data-i18n="INCIDENCIAS_TIT_HISTORIAL" /></h3>
            <div class="table-responsive">
                <asp:GridView ID="GridHistorial" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle mb-0 small">
                    <Columns>
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" DataFormatString="{0:g}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                        <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" AccessibleHeaderText="USUARIOS_COL_USUARIO" HtmlEncode="true" NullDisplayText="-" />
                        <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                            <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("EstadoNuevo")) %>' Text='<%# HttpUtility.HtmlEncode(EstadoTexto(Eval("EstadoNuevo"))) %>' /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Comentario" HeaderText="Comentario" AccessibleHeaderText="SINIESTROS_LBL_COMENTARIO" HtmlEncode="true" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </asp:Panel>
</asp:Content>
