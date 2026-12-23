<%@ Page Title="Reportes" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Reportes.aspx.cs" Inherits="CotizadorSeguros.GUI.Reportes" ClaveTitulo="REPORTES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mb-3">
        <h2 class="mb-0"><asp:Label runat="server" Text="Reportes" data-i18n="REPORTES_TIT" /></h2>
        <small class="text-muted"><asp:Label runat="server" Text="Conversión, primas emitidas, pólizas por vencer, mora y seguridad, con exportación a Excel y PDF" data-i18n="REPORTES_SUB" /></small>
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert" role="status"></asp:Panel>

    <%-- ---------- Periodo ---------- --%>
    <asp:Panel ID="PnlFiltros" runat="server" DefaultButton="BtnFiltrar" CssClass="card mb-3">
        <div class="card-body row g-2 align-items-end">
            <div class="col-6 col-md-3">
                <asp:Label runat="server" AssociatedControlID="TxtDesde" CssClass="form-label small" Text="Desde" data-i18n="SEGUSR_LBL_DESDE" />
                <asp:TextBox ID="TxtDesde" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-6 col-md-3">
                <asp:Label runat="server" AssociatedControlID="TxtHasta" CssClass="form-label small" Text="Hasta" data-i18n="SEGUSR_LBL_HASTA" />
                <asp:TextBox ID="TxtHasta" runat="server" CssClass="form-control form-control-sm" MaxLength="10" placeholder="AAAA/MM/DD" data-i18n-placeholder="LBL_FORMATO_FECHA" data-fecha="true" autocomplete="off" inputmode="numeric" />
            </div>
            <div class="col-12 col-md-3 d-flex gap-2">
                <asp:Button ID="BtnFiltrar" runat="server" CssClass="btn btn-sm btn-primary" Text="Filtrar" data-i18n="BITACORA_BTN_FILTRAR"
                    CausesValidation="false" OnClick="BtnFiltrar_Click" />
                <asp:Button ID="BtnLimpiar" runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Limpiar" data-i18n="BTN_LIMPIAR"
                    CausesValidation="false" OnClick="BtnLimpiar_Click" />
            </div>
            <div class="col-12">
                <small class="text-muted"><asp:Label runat="server" Text="El período se aplica a conversión, primas y seguridad. Las pólizas por vencer y la mora se cuentan desde hoy." data-i18n="REPORTES_AYUDA_PERIODO" /></small>
            </div>
        </div>
    </asp:Panel>

    <asp:PlaceHolder ID="PhGestion" runat="server">
        <%-- ---------- Conversion ---------- --%>
        <section class="card mb-3" aria-labelledby="titConversion">
            <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 mb-0" id="titConversion"><asp:Label runat="server" Text="Conversión de cotizaciones" data-i18n="REPORTES_TIT_CONVERSION" /></h3>
                <div class="d-flex gap-2">
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Excel (CSV)" data-i18n="REPORTES_BTN_CSV"
                        CommandName="Csv" CommandArgument="Conversion" OnCommand="Exportar_Command" CausesValidation="false" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="PDF" data-i18n="REPORTES_BTN_PDF"
                        CommandName="Pdf" CommandArgument="Conversion" OnCommand="Exportar_Command" CausesValidation="false" />
                </div>
            </div>
            <div class="card-body">
                <div class="row g-2 mb-3">
                    <div class="col-6 col-md-3"><div class="border rounded p-2 h-100">
                        <div class="small text-muted"><asp:Label runat="server" Text="Cotizadas" data-i18n="REPORTES_COL_COTIZADAS" /></div>
                        <div class="fs-4 fw-semibold text-nowrap"><asp:Literal ID="LitCotizadas" runat="server" /></div>
                    </div></div>
                    <div class="col-6 col-md-3"><div class="border rounded p-2 h-100">
                        <div class="small text-muted"><asp:Label runat="server" Text="Convertidas" data-i18n="REPORTES_COL_CONVERTIDAS" /></div>
                        <div class="fs-4 fw-semibold text-nowrap"><asp:Literal ID="LitConvertidas" runat="server" /></div>
                    </div></div>
                    <div class="col-6 col-md-3"><div class="border rounded p-2 h-100">
                        <div class="small text-muted"><asp:Label runat="server" Text="Vencidas" data-i18n="REPORTES_COL_VENCIDAS" /></div>
                        <div class="fs-4 fw-semibold text-nowrap"><asp:Literal ID="LitVencidas" runat="server" /></div>
                    </div></div>
                    <div class="col-6 col-md-3"><div class="border rounded p-2 h-100">
                        <div class="small text-muted"><asp:Label runat="server" Text="% de conversión" data-i18n="REPORTES_COL_CONVERSION" /></div>
                        <div class="fs-4 fw-semibold text-nowrap"><asp:Literal ID="LitConversion" runat="server" /></div>
                    </div></div>
                </div>
                <div class="table-responsive">
                    <asp:GridView ID="GridConversion" runat="server" AutoGenerateColumns="false" CssClass="table table-sm align-middle mb-0">
                        <Columns>
                            <asp:TemplateField HeaderText="Mes" AccessibleHeaderText="REPORTES_COL_MES">
                                <ItemTemplate><asp:Literal runat="server" Mode="Encode" Text='<%# Mes(Eval("Anio"), Eval("Mes")) %>' /></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Cotizadas" HeaderText="Cotizadas" AccessibleHeaderText="REPORTES_COL_COTIZADAS" DataFormatString="{0:N0}" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="Convertidas" HeaderText="Convertidas" AccessibleHeaderText="REPORTES_COL_CONVERTIDAS" DataFormatString="{0:N0}" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:BoundField DataField="Vencidas" HeaderText="Vencidas" AccessibleHeaderText="REPORTES_COL_VENCIDAS" DataFormatString="{0:N0}" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                            <asp:TemplateField HeaderText="% de conversión" AccessibleHeaderText="REPORTES_COL_CONVERSION" ItemStyle-CssClass="text-nowrap" HeaderStyle-CssClass="w-25">
                                <ItemTemplate>
                                    <div class="d-flex align-items-center gap-2">
                                        <progress class="flex-grow-1 reporte-barra" max="100" value='<%# ValorBarra(Eval("PorcentajeConversion")) %>' aria-hidden="true"></progress>
                                        <span class="text-end reporte-pct"><asp:Literal runat="server" Mode="Encode" Text='<%# Porcentaje(Eval("PorcentajeConversion")) %>' /></span>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </section>

        <%-- ---------- Primas ---------- --%>
        <section class="card mb-3" aria-labelledby="titPrimas">
            <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 mb-0" id="titPrimas"><asp:Label runat="server" Text="Primas emitidas" data-i18n="REPORTES_TIT_PRIMAS" /></h3>
                <div class="d-flex gap-2 align-items-center">
                    <span class="small text-nowrap"><asp:Literal ID="LitPrimasTotal" runat="server" Mode="Encode" /></span>
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Excel (CSV)" data-i18n="REPORTES_BTN_CSV"
                        CommandName="Csv" CommandArgument="Primas" OnCommand="Exportar_Command" CausesValidation="false" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="PDF" data-i18n="REPORTES_BTN_PDF"
                        CommandName="Pdf" CommandArgument="Primas" OnCommand="Exportar_Command" CausesValidation="false" />
                </div>
            </div>
            <div class="card-body row g-3">
                <asp:Repeater ID="RptPrimas" runat="server">
                    <ItemTemplate>
                        <div class="col-12 col-lg-6">
                            <h4 class="h6 text-muted"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Titulo") %>' /></h4>
                            <div class="table-responsive">
                                <table class="table table-sm align-middle mb-0">
                                    <thead><tr>
                                        <th scope="col"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Columna") %>' /></th>
                                        <th scope="col" class="text-end"><%: T("REPORTES_COL_POLIZAS") %></th>
                                        <th scope="col" class="text-end"><%: T("REPORTES_COL_PRIMA") %></th>
                                    </tr></thead>
                                    <tbody>
                                        <asp:Repeater runat="server" DataSource='<%# Eval("Grupos") %>'>
                                            <ItemTemplate>
                                                <tr>
                                                    <td><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Grupo") %>' /></td>
                                                    <td class="text-end text-nowrap"><%# MostrarNumero(Eval("Cantidad")) %></td>
                                                    <td class="text-end text-nowrap"><%# MostrarMoneda(Eval("Monto")) %></td>
                                                </tr>
                                            </ItemTemplate>
                                        </asp:Repeater>
                                    </tbody>
                                </table>
                            </div>
                            <asp:PlaceHolder runat="server" Visible='<%# (int)Eval("Cantidad") == 0 %>'>
                                <p class="small text-muted mb-0"><%: T("REPORTES_VACIO") %></p>
                            </asp:PlaceHolder>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>

        <%-- ---------- Por vencer ---------- --%>
        <section class="card mb-3" aria-labelledby="titPorVencer">
            <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 mb-0" id="titPorVencer"><asp:Label runat="server" Text="Pólizas por vencer" data-i18n="REPORTES_TIT_PORVENCER" /></h3>
                <div class="d-flex gap-2 align-items-center">
                    <asp:Label runat="server" AssociatedControlID="DdlDias" CssClass="small mb-0 text-nowrap" Text="Vencen en" data-i18n="REPORTES_LBL_VENCEN_EN" />
                    <asp:DropDownList ID="DdlDias" runat="server" CssClass="form-select form-select-sm w-auto" AutoPostBack="true" OnSelectedIndexChanged="DdlDias_SelectedIndexChanged" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Excel (CSV)" data-i18n="REPORTES_BTN_CSV"
                        CommandName="Csv" CommandArgument="PorVencer" OnCommand="Exportar_Command" CausesValidation="false" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="PDF" data-i18n="REPORTES_BTN_PDF"
                        CommandName="Pdf" CommandArgument="PorVencer" OnCommand="Exportar_Command" CausesValidation="false" />
                </div>
            </div>
            <div class="card-body p-0 table-responsive">
                <asp:GridView ID="GridPorVencer" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-hover align-middle mb-0">
                    <EmptyDataTemplate><p class="text-muted p-3 mb-0"><asp:Label runat="server" Text="No hay pólizas que venzan en ese plazo." data-i18n="REPORTES_POR_VENCER_VACIO" /></p></EmptyDataTemplate>
                    <Columns>
                        <asp:BoundField DataField="NumeroPoliza" HeaderText="Póliza" AccessibleHeaderText="REPORTES_COL_POLIZA" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" AccessibleHeaderText="REPORTES_COL_CLIENTE" />
                        <asp:BoundField DataField="Producto" HeaderText="Producto" AccessibleHeaderText="REPORTES_COL_PRODUCTO" />
                        <asp:BoundField DataField="FechaFin" HeaderText="Vence" AccessibleHeaderText="REPORTES_COL_VENCE" DataFormatString="{0:d}" ItemStyle-CssClass="celda-fecha" HeaderStyle-CssClass="celda-fecha" />
                        <asp:BoundField DataField="Dias" HeaderText="Días" AccessibleHeaderText="REPORTES_COL_DIAS" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                        <asp:BoundField DataField="Prima" HeaderText="Prima" AccessibleHeaderText="REPORTES_COL_PRIMA" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                        <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="COL_ACCIONES" ItemStyle-CssClass="text-end text-nowrap" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-primary"
                                    NavigateUrl='<%# "PolizaDetalle.aspx?id=" + Eval("Id") %>' Text="Detalle" data-i18n="POLIZAS_BTN_DETALLE" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </section>

        <%-- ---------- Mora (M-04) ---------- --%>
        <section class="card mb-3" aria-labelledby="titMora">
            <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 mb-0" id="titMora"><asp:Label runat="server" Text="Pólizas con cuotas vencidas" data-i18n="REPORTES_TIT_MORA" /></h3>
                <div class="d-flex gap-2">
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Excel (CSV)" data-i18n="REPORTES_BTN_CSV"
                        CommandName="Csv" CommandArgument="Mora" OnCommand="Exportar_Command" CausesValidation="false" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="PDF" data-i18n="REPORTES_BTN_PDF"
                        CommandName="Pdf" CommandArgument="Mora" OnCommand="Exportar_Command" CausesValidation="false" />
                </div>
            </div>
            <div class="card-body p-0 table-responsive">
                <asp:GridView ID="GridMora" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-hover align-middle mb-0">
                    <EmptyDataTemplate><p class="text-muted p-3 mb-0"><asp:Label runat="server" Text="No hay cuotas vencidas." data-i18n="CUOTAS_VACIO" /></p></EmptyDataTemplate>
                    <Columns>
                        <asp:BoundField DataField="NumeroPoliza" HeaderText="Póliza" AccessibleHeaderText="REPORTES_COL_POLIZA" ItemStyle-CssClass="celda-codigo" HeaderStyle-CssClass="celda-codigo" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" AccessibleHeaderText="REPORTES_COL_CLIENTE" />
                        <asp:TemplateField HeaderText="Estado" AccessibleHeaderText="COL_ESTADO">
                            <ItemTemplate><asp:Label runat="server" CssClass='<%# EstadoCss(Eval("Estado")) %>' Text='<%# HttpUtility.HtmlEncode(TEnum(Eval("Estado"))) %>' /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Cuotas" HeaderText="Cuotas vencidas" AccessibleHeaderText="REPORTES_COL_CUOTAS" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                        <asp:BoundField DataField="Dias" HeaderText="Días de atraso" AccessibleHeaderText="REPORTES_COL_ATRASO" ItemStyle-CssClass="celda-cantidad" HeaderStyle-CssClass="celda-cantidad" />
                        <asp:BoundField DataField="Importe" HeaderText="Adeudado" AccessibleHeaderText="REPORTES_COL_ADEUDADO" DataFormatString="{0:C2}" ItemStyle-CssClass="celda-monto" HeaderStyle-CssClass="celda-monto" />
                        <asp:TemplateField HeaderText="Acciones" AccessibleHeaderText="COL_ACCIONES" ItemStyle-CssClass="text-end text-nowrap" HeaderStyle-CssClass="text-end">
                            <ItemTemplate>
                                <asp:HyperLink runat="server" CssClass="btn btn-sm btn-outline-primary"
                                    NavigateUrl='<%# "PolizaDetalle.aspx?id=" + Eval("Id") %>' Text="Detalle" data-i18n="POLIZAS_BTN_DETALLE" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </section>
    </asp:PlaceHolder>

    <%-- ---------- Seguridad (solo quien gestiona incidencias) ---------- --%>
    <asp:PlaceHolder ID="PhSeguridad" runat="server">
        <section class="card mb-3" aria-labelledby="titSeguridad">
            <div class="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 mb-0" id="titSeguridad"><asp:Label runat="server" Text="Seguridad" data-i18n="REPORTES_TIT_SEGURIDAD" /></h3>
                <div class="d-flex gap-2">
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="Excel (CSV)" data-i18n="REPORTES_BTN_CSV"
                        CommandName="Csv" CommandArgument="Seguridad" OnCommand="Exportar_Command" CausesValidation="false" />
                    <asp:Button runat="server" CssClass="btn btn-sm btn-outline-secondary" Text="PDF" data-i18n="REPORTES_BTN_PDF"
                        CommandName="Pdf" CommandArgument="Seguridad" OnCommand="Exportar_Command" CausesValidation="false" />
                </div>
            </div>
            <div class="card-body row g-3">
                <asp:Repeater ID="RptSeguridad" runat="server">
                    <ItemTemplate>
                        <div class="col-12 col-lg-4">
                            <h4 class="h6 text-muted"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Titulo") %>' /></h4>
                            <div class="table-responsive">
                                <table class="table table-sm align-middle mb-0">
                                    <tbody>
                                        <asp:Repeater runat="server" DataSource='<%# Eval("Grupos") %>'>
                                            <ItemTemplate>
                                                <tr>
                                                    <td><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Grupo") %>' /></td>
                                                    <td class="text-end text-nowrap"><%# MostrarNumero(Eval("Cantidad")) %></td>
                                                </tr>
                                            </ItemTemplate>
                                        </asp:Repeater>
                                    </tbody>
                                </table>
                            </div>
                            <asp:PlaceHolder runat="server" Visible='<%# (int)Eval("Cantidad") == 0 %>'>
                                <p class="small text-muted mb-0"><%: T("REPORTES_VACIO") %></p>
                            </asp:PlaceHolder>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>
    </asp:PlaceHolder>
</asp:Content>
