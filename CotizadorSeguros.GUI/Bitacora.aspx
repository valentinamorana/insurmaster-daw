<%@ Page Title="Bitacora" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Bitacora.aspx.cs" Inherits="CotizadorSeguros.GUI.Bitacora" ClaveTitulo="BITACORA_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3"><asp:Label runat="server" Text="Bitacora del sistema" data-i18n="BITACORA_TIT" /></h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <asp:Panel runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Filtros" data-i18n="BITACORA_LBL_FILTROS" /></h3></div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="TxtDesde" CssClass="form-label" Text="Desde" data-i18n="BITACORA_LBL_DESDE" />
                    <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="TxtHasta" CssClass="form-label" Text="Hasta (exclusivo)" data-i18n="BITACORA_LBL_HASTA" />
                    <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
                    <asp:CustomValidator ID="CvalRango" runat="server"
                        OnServerValidate="CvalRango_ServerValidate"
                        ErrorMessage="Rango de fechas inválido" data-i18n="BITACORA_VAL_RANGO" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-2">
                    <asp:Label runat="server" AssociatedControlID="DdlSeveridad" CssClass="form-label" Text="Severidad" data-i18n="BITACORA_LBL_SEVERIDAD" />
                    <asp:DropDownList ID="DdlSeveridad" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todas)" data-i18n="BITACORA_LBL_TODAS" />
                        <asp:ListItem Value="Info" Text="Información" data-i18n="SEVERIDADBITACORA_INFO" />
                        <asp:ListItem Value="Warning" Text="Advertencia" data-i18n="SEVERIDADBITACORA_WARNING" />
                        <asp:ListItem Value="Error" Text="Error" data-i18n="SEVERIDADBITACORA_ERROR" />
                        <asp:ListItem Value="Critical" Text="Crítico" data-i18n="SEVERIDADBITACORA_CRITICAL" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-2">
                    <asp:Label runat="server" AssociatedControlID="DdlTipoEvento" CssClass="form-label" Text="Tipo evento" data-i18n="BITACORA_LBL_TIPO_EVENTO" />
                    <asp:DropDownList ID="DdlTipoEvento" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="(todos)" data-i18n="BITACORA_LBL_TODOS" />
                        <asp:ListItem Value="LoginOk" Text="Inicio de sesión" data-i18n="TIPOEVENTOBITACORA_LOGINOK" />
                        <asp:ListItem Value="LoginFail" Text="Inicio de sesión fallido" data-i18n="TIPOEVENTOBITACORA_LOGINFAIL" />
                        <asp:ListItem Value="Logout" Text="Cierre de sesión" data-i18n="TIPOEVENTOBITACORA_LOGOUT" />
                        <asp:ListItem Value="Alta" Text="Alta" data-i18n="TIPOEVENTOBITACORA_ALTA" />
                        <asp:ListItem Value="Modificacion" Text="Modificación" data-i18n="TIPOEVENTOBITACORA_MODIFICACION" />
                        <asp:ListItem Value="Baja" Text="Baja" data-i18n="TIPOEVENTOBITACORA_BAJA" />
                        <asp:ListItem Value="Emision" Text="Emisión" data-i18n="TIPOEVENTOBITACORA_EMISION" />
                        <asp:ListItem Value="Endoso" Text="Endoso" data-i18n="TIPOEVENTOBITACORA_ENDOSO" />
                        <asp:ListItem Value="CambioPermiso" Text="Cambio de permisos" data-i18n="TIPOEVENTOBITACORA_CAMBIOPERMISO" />
                        <asp:ListItem Value="Sistema" Text="Sistema" data-i18n="TIPOEVENTOBITACORA_SISTEMA" />
                        <asp:ListItem Value="ActividadSospechosa" Text="Actividad sospechosa" data-i18n="TIPOEVENTOBITACORA_ACTIVIDADSOSPECHOSA" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-2">
                    <asp:Label runat="server" AssociatedControlID="DdlModulo" CssClass="form-label" Text="Modulo" data-i18n="BITACORA_LBL_MODULO" />
                    <asp:DropDownList ID="DdlModulo" runat="server" CssClass="form-select" />
                </div>
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="TxtUsuarioId" CssClass="form-label" Text="Usuario (id)" data-i18n="BITACORA_LBL_USUARIO_ID" />
                    <asp:TextBox ID="TxtUsuarioId" runat="server" CssClass="form-control" TextMode="Number" />
                    <asp:RangeValidator ID="RvUsuarioId" runat="server" ControlToValidate="TxtUsuarioId"
                        Type="Integer" MinimumValue="1" MaximumValue="2147483647"
                        ErrorMessage="Id inválido" data-i18n="BITACORA_VAL_USUARIO_ID" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitFiltro" />
                </div>
                <div class="col-md-9 d-flex align-items-end gap-2">
                    <asp:Button ID="BtnFiltrar" runat="server" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR" CssClass="btn btn-primary" OnClick="BtnFiltrar_Click" ValidationGroup="BitFiltro" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-outline-secondary" CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card mb-3">
        <div class="card-header"><h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Exportar a PDF" data-i18n="BITACORA_LBL_EXPORTAR" /></h3></div>
        <div class="card-body">
            <div class="row g-3 align-items-end">
                <div class="col-md-3">
                    <asp:Label runat="server" AssociatedControlID="TxtDias" CssClass="form-label" Text="Últimos días" data-i18n="BITACORA_LBL_DIAS" />
                    <asp:TextBox ID="TxtDias" runat="server" CssClass="form-control" TextMode="Number" Text="7" min="1" max="365" />
                </div>
                <div class="col-md-9">
                    <asp:Button ID="BtnPdf" runat="server" Text="Descargar PDF" data-i18n="BITACORA_BTN_PDF" CssClass="btn btn-primary" OnClick="BtnPdf_Click" ValidationGroup="BitPdf" />
                </div>
                <div class="col-12 mt-1">
                    <small class="text-muted"><asp:Label runat="server" Text="Descarga todos los eventos de los últimos días indicados, contando hoy (1 = solo hoy, máximo 365)." data-i18n="BITACORA_AYUDA_DIAS" /></small>
                    <%-- Sin d-block en los validadores: su !important pisaba el display:none
                         de Display="Dynamic" y los dos mensajes quedaban siempre visibles. --%>
                    <div>
                    <asp:RequiredFieldValidator ID="RfvDias" runat="server" ControlToValidate="TxtDias"
                        ErrorMessage="Ingresá una cantidad de días entre 1 y 365." data-i18n="BITACORA_VAL_DIAS" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitPdf" />
                    <asp:RangeValidator ID="RvDias" runat="server" ControlToValidate="TxtDias"
                        Type="Integer" MinimumValue="1" MaximumValue="365"
                        ErrorMessage="Ingresá una cantidad de días entre 1 y 365." data-i18n="BITACORA_VAL_DIAS" CssClass="text-danger" Display="Dynamic"
                        ValidationGroup="BitPdf" />
                    </div>
                </div>
            </div>
        </div>
    </div>

    <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
            <h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Eventos" data-i18n="BITACORA_LBL_EVENTOS" /></h3>
            <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridEventos" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0 small"
                          AllowPaging="true" AllowCustomPaging="true" PageSize="50"
                          OnPageIndexChanging="GridEventos_PageIndexChanging"
                          AllowSorting="true" OnSorting="GridEventos_Sorting"
                          DataKeyNames="Id">
                <Columns>
                    <asp:BoundField DataField="Id" HeaderText="#" SortExpression="Id" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" AccessibleHeaderText="COL_FECHA" SortExpression="Fecha" DataFormatString="{0:G}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Severidad" AccessibleHeaderText="BITACORA_LBL_SEVERIDAD" SortExpression="Severidad" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo">
                        <ItemTemplate>
                            <asp:Label runat="server" CssClass='<%# SeveridadCss(Eval("Severidad")) %>' Text='<%# HttpUtility.HtmlEncode(TEnum(Eval("Severidad"))) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Tipo" AccessibleHeaderText="BITACORA_COL_TIPO" SortExpression="TipoEvento">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TEnum(Eval("TipoEvento")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Modulo" AccessibleHeaderText="BITACORA_LBL_MODULO" SortExpression="Modulo">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# TModulo(Eval("Modulo")) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" AccessibleHeaderText="BITACORA_COL_USUARIO" SortExpression="NombreUsuario" />
                    <asp:BoundField DataField="IpAddress" HeaderText="IP" AccessibleHeaderText="BITACORA_COL_IP" ItemStyle-CssClass="celda-ip" HeaderStyle-CssClass="celda-ip" />
                    <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" AccessibleHeaderText="COL_DESCRIPCION" ItemStyle-CssClass="celda-descripcion" HeaderStyle-CssClass="celda-descripcion" />
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin eventos para los filtros aplicados." data-i18n="BITACORA_VACIO" /></div></EmptyDataTemplate>
                <PagerStyle CssClass="bg-body-tertiary p-2" HorizontalAlign="Center" />
            </asp:GridView>
        </div>
    </div>
</asp:Content>
