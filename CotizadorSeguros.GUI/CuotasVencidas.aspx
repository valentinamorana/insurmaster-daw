<%@ Page Title="Cuotas vencidas" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="CuotasVencidas.aspx.cs" Inherits="CotizadorSeguros.GUI.CuotasVencidas" ClaveTitulo="CUOTAS_TIT_VENCIDAS" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Cuotas vencidas" data-i18n="CUOTAS_TIT_VENCIDAS" /></h2>
        <small class="text-muted"><asp:Label ID="LblSub" runat="server" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

    <%-- ---------- Pago de una cuota (?cuota=N, desde esta lista o desde la poliza) ---------- --%>
    <asp:Panel ID="PnlPago" runat="server" Visible="false" DefaultButton="BtnPagar" CssClass="card mb-3">
        <div class="card-header"><asp:Label ID="LblPagoTitulo" runat="server" CssClass="fw-semibold" /></div>
        <div class="card-body">
            <dl class="row small mb-3">
                <dt class="col-sm-3"><asp:Label runat="server" Text="Cliente" data-i18n="POLIZAS_COL_CLIENTE" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitCliente" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Vence" data-i18n="CUOTAS_COL_VENCE" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitVence" runat="server" Mode="Encode" /></dd>
                <dt class="col-sm-3"><asp:Label runat="server" Text="Importe" data-i18n="CUOTAS_COL_IMPORTE" /></dt>
                <dd class="col-sm-9"><asp:Literal ID="LitImporte" runat="server" Mode="Encode" /></dd>
            </dl>
            <div class="row g-3 align-items-end">
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="DdlMedio" CssClass="form-label small" Text="Medio de pago" data-i18n="CUOTAS_LBL_MEDIO" />
                    <asp:DropDownList ID="DdlMedio" runat="server" CssClass="form-select form-select-sm" />
                    <asp:RequiredFieldValidator ID="RfvMedio" runat="server" ControlToValidate="DdlMedio" InitialValue="" ValidationGroup="Pago"
                        ErrorMessage="Elegí el medio de pago." data-i18n="CUOTAS_VAL_MEDIO" CssClass="text-danger small" Display="Dynamic" />
                </div>
                <div class="col-md-8 d-flex gap-2">
                    <asp:Button ID="BtnPagar" runat="server" CssClass="btn btn-sm btn-primary" Text="Registrar pago" data-i18n="CUOTAS_BTN_PAGAR"
                        ValidationGroup="Pago" OnClick="BtnPagar_Click" />
                    <asp:HyperLink ID="LnkCancelar" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <%-- ---------- Filtro ---------- --%>
    <asp:Panel ID="PnlFiltros" runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-body row g-2 align-items-end">
            <div class="col-md-4">
                <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small" Text="Cliente o póliza" data-i18n="CUOTAS_LBL_BUSCAR" />
                <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm" MaxLength="60" />
            </div>
            <div class="col-md-4 d-flex gap-2">
                <asp:Button ID="BtnFiltrar" runat="server" CssClass="btn btn-sm btn-primary" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR"
                    CausesValidation="false" OnClick="BtnFiltrar_Click" />
                <asp:Button ID="BtnLimpiar" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Limpiar" data-i18n="BTN_LIMPIAR"
                    CausesValidation="false" OnClick="BtnLimpiar_Click" />
            </div>
        </div>
    </asp:Panel>

    <div class="card">
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="GridCuotas" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0"
                AllowPaging="true" PageSize="15" OnPageIndexChanging="GridCuotas_PageIndexChanging"
                PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="NumeroPoliza" HeaderText="Póliza" AccessibleHeaderText="REPORTES_COL_POLIZA" HtmlEncode="true" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                    <asp:BoundField DataField="NombreCliente" HeaderText="Cliente" AccessibleHeaderText="POLIZAS_COL_CLIENTE" HtmlEncode="true" />
                    <asp:TemplateField HeaderText="Cuota" AccessibleHeaderText="CUOTAS_COL_NUMERO" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Numero") + "/" + Eval("TotalCuotas") %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="FechaVencimiento" HeaderText="Vence" AccessibleHeaderText="CUOTAS_COL_VENCE" DataFormatString="{0:d}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                    <asp:TemplateField HeaderText="Días de atraso" AccessibleHeaderText="REPORTES_COL_ATRASO" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad">
                        <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Atraso(Container.DataItem) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="Importe" HeaderText="Importe" AccessibleHeaderText="CUOTAS_COL_IMPORTE" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                    <asp:TemplateField HeaderText="Estado de la póliza" AccessibleHeaderText="CUOTAS_COL_ESTADO_POLIZA">
                        <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("EstadoPoliza")) %>' Text='<%# HttpUtility.HtmlEncode(TEnum(Eval("EstadoPoliza"))) %>' /></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="COL_ACCIONES" ItemStyle-CssClass="text-end text-nowrap" HeaderStyle-CssClass="text-end">
                        <ItemTemplate>
                            <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-primary"
                                NavigateUrl='<%# "CuotasVencidas.aspx?cuota=" + Eval("Id") %>' Text="Registrar pago" data-i18n="CUOTAS_BTN_PAGAR" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-4 text-center text-muted"><asp:Label runat="server" Text="No hay cuotas vencidas." data-i18n="CUOTAS_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
