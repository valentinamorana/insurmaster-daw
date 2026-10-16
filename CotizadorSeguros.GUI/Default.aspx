<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="Default.aspx.cs" Inherits="CotizadorSeguros.GUI.Default" ClaveTitulo="DASHBOARD_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <%-- ---------- Encabezado ---------- --%>
    <div class="dashboard-hero text-center mb-4">
        <h2 class="mb-1"><asp:Label runat="server" Text="Dashboard" data-i18n="DASHBOARD_TIT" /></h2>
        <p class="lead text-muted mb-1">
            <asp:Label runat="server" Text="Bienvenido" data-i18n="DASHBOARD_LBL_BIENVENIDO" />,
            <strong><asp:Label ID="LblUsuario" runat="server" Text="usuario" /></strong>
        </p>
        <p class="small text-muted mb-0">
            <asp:Image runat="server" ImageUrl="~/Content/iconos/reloj-gris.svg" Width="14" Height="14" GenerateEmptyAlternateText="true" />
            <asp:Label ID="LblFecha" runat="server" Text="2026/01/01" />
        </p>
    </div>

    <%-- ---------- Aviso del backup automatico (se muestra una sola vez) ---------- --%>
    <asp:Panel ID="PnlAvisoBackup" runat="server" CssClass="alert alert-info alert-dismissible fade show" role="status" Visible="false">
        <asp:Label ID="LblAvisoBackup" runat="server" Text="Resultado del backup automático." />
        <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="alert" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
    </asp:Panel>

    <%-- ---------- Integridad comprometida (VER_BITACORA / WEBMASTER) ---------- --%>
    <asp:Panel ID="PnlIntegridad" runat="server" CssClass="alert alert-danger" role="alert" Visible="false">
        <h3 class="h5 alert-heading mb-2"><asp:Label runat="server" Text="Integridad comprometida" data-i18n="DASHBOARD_LBL_INTEGRIDAD" /></h3>
        <asp:GridView ID="GrdIntegridad" runat="server" AutoGenerateColumns="false" GridLines="None" UseAccessibleHeader="true"
            CssClass="table table-sm table-borderless align-middle mb-2 small" EnableViewState="false">
            <Columns>
                <asp:TemplateField HeaderText="Dónde" AccessibleHeaderText="DASHBOARD_COL_DONDE">
                    <HeaderStyle Width="38%" />
                    <ItemStyle CssClass="text-nowrap" />
                    <ItemTemplate>
                        <strong><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Ubicacion") %>' /></strong>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Problema" HeaderText="Qué pasó" AccessibleHeaderText="DASHBOARD_COL_QUE_PASO" />
            </Columns>
        </asp:GridView>
        <details class="mb-2 small">
            <summary class="text-muted"><asp:Label runat="server" Text="Detalle técnico" data-i18n="DASHBOARD_LBL_DETALLE" /></summary>
            <asp:BulletedList ID="BltDetalleIntegridad" runat="server" DataTextField="Descripcion" CssClass="mb-0 mt-1 font-monospace" EnableViewState="false" />
        </details>
        <div>
            <asp:HyperLink runat="server" NavigateUrl="~/Bitacora.aspx?modulo=Integridad" CssClass="btn btn-sm btn-outline-danger me-2"
                Text="Bitácora" data-i18n="MENU_BITACORA" />
            <asp:Button ID="BtnRestablecer" runat="server" Text="Aceptar cambios" data-i18n="DASHBOARD_BTN_ACEPTAR"
                CssClass="btn btn-sm btn-warning" Visible="false"
                OnClick="BtnRestablecer_Click" />
        </div>
    </asp:Panel>

    <%-- ---------- Indicadores ---------- --%>
    <asp:ListView ID="LvIndicadores" runat="server" EnableViewState="false">
        <LayoutTemplate>
            <div class="row g-3 justify-content-center mb-4">
                <asp:PlaceHolder ID="itemPlaceholder" runat="server" />
            </div>
        </LayoutTemplate>
        <ItemTemplate>
            <div class="col-6 col-md-4 col-lg">
                <asp:HyperLink runat="server" NavigateUrl='<%# Eval("Url") %>' CssClass="card kpi h-100 text-center text-decoration-none">
                    <div class="card-body">
                        <div class="icono-circulo mx-auto mb-2">
                            <asp:Image runat="server" ImageUrl='<%# "~/Content/iconos/" + Eval("Icono") + ".svg" %>' Width="24" Height="24" GenerateEmptyAlternateText="true" />
                        </div>
                        <div class="kpi-valor"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Valor") %>' /></div>
                        <div class="kpi-titulo"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Titulo") %>' /></div>
                    </div>
                </asp:HyperLink>
            </div>
        </ItemTemplate>
    </asp:ListView>

    <%-- ---------- Modulos principales ---------- --%>
    <div class="row g-3 justify-content-center mb-4">
        <asp:Panel ID="PnlModClientes" runat="server" CssClass="col-md-6 col-lg-4">
            <div class="card tarjeta-modulo h-100 text-center">
                <div class="card-body d-flex flex-column align-items-center">
                    <div class="icono-circulo mb-3">
                        <asp:Image runat="server" ImageUrl="~/Content/iconos/clientes.svg" Width="24" Height="24" GenerateEmptyAlternateText="true" />
                    </div>
                    <h3 class="h5 card-title"><asp:Label runat="server" Text="Clientes" data-i18n="MENU_CLIENTES" /></h3>
                    <p class="text-muted flex-grow-1"><asp:Label runat="server" Text="ABM y consulta de clientes" data-i18n="DASHBOARD_LBL_CLIENTES_DESC" /></p>
                    <asp:HyperLink runat="server" NavigateUrl="~/Clientes.aspx" CssClass="btn btn-primary" Text="Administrar" data-i18n="BTN_ADMINISTRAR" />
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="PnlModCotizaciones" runat="server" CssClass="col-md-6 col-lg-4">
            <div class="card tarjeta-modulo h-100 text-center">
                <div class="card-body d-flex flex-column align-items-center">
                    <div class="icono-circulo mb-3">
                        <asp:Image runat="server" ImageUrl="~/Content/iconos/cotizaciones.svg" Width="24" Height="24" GenerateEmptyAlternateText="true" />
                    </div>
                    <h3 class="h5 card-title"><asp:Label runat="server" Text="Cotizaciones" data-i18n="MENU_COTIZACIONES" /></h3>
                    <p class="text-muted flex-grow-1"><asp:Label runat="server" Text="Generar cotizaciones (individuales o de flota) y consultar las existentes" data-i18n="DASHBOARD_LBL_COTIZACIONES_DESC" /></p>
                    <div class="d-flex flex-wrap gap-2 justify-content-center">
                        <asp:HyperLink runat="server" NavigateUrl="~/Cotizar.aspx" CssClass="btn btn-primary" Text="Nueva cotización" data-i18n="COTIZACIONES_BTN_NUEVA" />
                        <asp:HyperLink runat="server" NavigateUrl="~/Cotizaciones.aspx" CssClass="btn btn-outline-primary" Text="Ver cotizaciones" data-i18n="DASHBOARD_BTN_VER_COTIZACIONES" />
                    </div>
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="PnlModPolizas" runat="server" CssClass="col-md-6 col-lg-4">
            <div class="card tarjeta-modulo h-100 text-center">
                <div class="card-body d-flex flex-column align-items-center">
                    <div class="icono-circulo mb-3">
                        <asp:Image runat="server" ImageUrl="~/Content/iconos/polizas.svg" Width="24" Height="24" GenerateEmptyAlternateText="true" />
                    </div>
                    <h3 class="h5 card-title"><asp:Label runat="server" Text="Pólizas" data-i18n="MENU_POLIZAS" /></h3>
                    <p class="text-muted flex-grow-1"><asp:Label runat="server" Text="Emitir, endosar y consultar pólizas" data-i18n="DASHBOARD_LBL_POLIZAS_DESC" /></p>
                    <asp:HyperLink runat="server" NavigateUrl="~/Polizas.aspx" CssClass="btn btn-primary" Text="Pólizas" data-i18n="MENU_POLIZAS" />
                </div>
            </div>
        </asp:Panel>
    </div>

    <%-- ---------- Graficos ---------- --%>
    <asp:Panel ID="PnlGraficos" runat="server" CssClass="row g-3 justify-content-center align-items-start mb-4">
        <asp:Panel ID="PnlGraficoMes" runat="server" CssClass="col-lg-7">
            <div class="card">
                <div class="card-body">
                    <h3 class="h6 fw-semibold mb-0 text-center">
                        <asp:Label ID="LblTituloGraficoMes" runat="server" Text="Cotizaciones y pólizas emitidas por mes" data-i18n="DASHBOARD_GRAF_MES" />
                    </h3>
                    <p class="small text-muted text-center mb-2">
                        <asp:Label ID="LblSubtituloGraficoMes" runat="server" Text="Últimos 6 meses" data-i18n="DASHBOARD_GRAF_MES_SUB" data-i18n-arg="6" />
                    </p>
                    <div class="grafico-chart">
                        <asp:Chart ID="ChartPorMes" runat="server" Width="640px" Height="270px" BackColor="White" Palette="None"
                            AntiAliasing="All" TextAntiAliasingQuality="High" BorderlineWidth="0"
                            AlternateText="Gráfico de columnas: cotizaciones y pólizas emitidas por mes en los últimos 6 meses. Los datos están en la tabla de abajo.">
                            <Series>
                                <asp:Series Name="Cotizaciones" ChartType="Column" ChartArea="Principal" Legend="Leyenda" LegendText="Cotizaciones"
                                    Color="#b0303f" BorderWidth="0" CustomProperties="PointWidth=0.6" ToolTip="#VALX · #LEGENDTEXT: #VALY" />
                                <asp:Series Name="Polizas" ChartType="Column" ChartArea="Principal" Legend="Leyenda" LegendText="Pólizas emitidas"
                                    Color="#2a78d6" BorderWidth="0" CustomProperties="PointWidth=0.6" ToolTip="#VALX · #LEGENDTEXT: #VALY" />
                            </Series>
                            <ChartAreas>
                                <asp:ChartArea Name="Principal" BackColor="White" BorderWidth="0">
                                    <AxisX LineColor="#ced4da" Interval="1" IsLabelAutoFit="false">
                                        <MajorGrid Enabled="false" />
                                        <MajorTickMark Enabled="false" />
                                        <LabelStyle ForeColor="#6c757d" Font="Segoe UI, 8.25pt" />
                                    </AxisX>
                                    <AxisY LineColor="Transparent" Minimum="0" IsLabelAutoFit="false">
                                        <MajorGrid LineColor="#e9ecef" LineWidth="1" />
                                        <MajorTickMark Enabled="false" />
                                        <LabelStyle ForeColor="#6c757d" Font="Segoe UI, 8.25pt" Format="0" />
                                    </AxisY>
                                </asp:ChartArea>
                            </ChartAreas>
                            <Legends>
                                <asp:Legend Name="Leyenda" Docking="Bottom" Alignment="Center" BackColor="Transparent"
                                    ForeColor="#22262b" Font="Segoe UI, 9pt" IsTextAutoFit="false" />
                            </Legends>
                        </asp:Chart>
                    </div>
                    <details class="grafico-datos">
                        <summary><asp:Label runat="server" Text="Ver datos en tabla" data-i18n="DASHBOARD_VER_DATOS" /></summary>
                        <asp:GridView ID="GrdPorMes" runat="server" AutoGenerateColumns="false" GridLines="None" UseAccessibleHeader="true"
                            CssClass="table table-sm mb-0 mt-2" EnableViewState="false">
                            <Columns>
                                <asp:BoundField DataField="Mes" HeaderText="Mes" AccessibleHeaderText="DASHBOARD_COL_MES" />
                                <asp:BoundField DataField="Cotizaciones" HeaderText="Cotizaciones" AccessibleHeaderText="MENU_COTIZACIONES">
                                    <HeaderStyle CssClass="text-end" />
                                    <ItemStyle CssClass="text-end" />
                                </asp:BoundField>
                                <asp:BoundField DataField="Polizas" HeaderText="Pólizas emitidas" AccessibleHeaderText="DASHBOARD_LBL_POLIZAS_EMITIDAS">
                                    <HeaderStyle CssClass="text-end" />
                                    <ItemStyle CssClass="text-end" />
                                </asp:BoundField>
                            </Columns>
                        </asp:GridView>
                    </details>
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="PnlGraficoZona" runat="server" CssClass="col-lg-5">
            <div class="card">
                <div class="card-body">
                    <h3 class="h6 fw-semibold mb-0 text-center">
                        <asp:Label runat="server" Text="Clientes por zona" data-i18n="DASHBOARD_GRAF_ZONA" />
                    </h3>
                    <p class="small text-muted text-center mb-2">
                        <asp:Label runat="server" Text="Clientes activos" data-i18n="DASHBOARD_GRAF_ZONA_SUB" />
                    </p>
                    <div class="grafico-chart">
                        <asp:Chart ID="ChartPorZona" runat="server" Width="420px" Height="220px" BackColor="White" Palette="None"
                            AntiAliasing="All" TextAntiAliasingQuality="High" BorderlineWidth="0"
                            AlternateText="Gráfico de barras: cantidad de clientes activos por zona. Los datos están en la tabla de abajo.">
                            <Series>
                                <asp:Series Name="Clientes" ChartType="Bar" ChartArea="Principal" Color="#b0303f" BorderWidth="0"
                                    CustomProperties="PointWidth=0.6" IsValueShownAsLabel="true" LabelForeColor="#22262b"
                                    Font="Segoe UI, 9pt, style=Bold" IsVisibleInLegend="false" />
                            </Series>
                            <ChartAreas>
                                <asp:ChartArea Name="Principal" BackColor="White" BorderWidth="0">
                                    <AxisX LineColor="#ced4da" Interval="1" IsReversed="true" IsLabelAutoFit="false">
                                        <MajorGrid Enabled="false" />
                                        <MajorTickMark Enabled="false" />
                                        <LabelStyle ForeColor="#495057" Font="Segoe UI, 9pt" />
                                    </AxisX>
                                    <AxisY Enabled="False" Minimum="0">
                                        <MajorGrid LineColor="#e9ecef" LineWidth="1" />
                                        <MajorTickMark Enabled="false" />
                                        <LabelStyle ForeColor="#6c757d" Font="Segoe UI, 8.25pt" />
                                    </AxisY>
                                </asp:ChartArea>
                            </ChartAreas>
                        </asp:Chart>
                    </div>
                    <details class="grafico-datos">
                        <summary><asp:Label runat="server" Text="Ver datos en tabla" data-i18n="DASHBOARD_VER_DATOS" /></summary>
                        <asp:GridView ID="GrdPorZona" runat="server" AutoGenerateColumns="false" GridLines="None" UseAccessibleHeader="true"
                            CssClass="table table-sm mb-0 mt-2" EnableViewState="false">
                            <Columns>
                                <asp:BoundField DataField="Zona" HeaderText="Zona" AccessibleHeaderText="CLIENTES_LBL_ZONA" />
                                <asp:BoundField DataField="Clientes" HeaderText="Clientes" AccessibleHeaderText="MENU_CLIENTES">
                                    <HeaderStyle CssClass="text-end" />
                                    <ItemStyle CssClass="text-end" />
                                </asp:BoundField>
                            </Columns>
                        </asp:GridView>
                    </details>
                </div>
            </div>
        </asp:Panel>
    </asp:Panel>

    <div class="row g-4 justify-content-center">
        <%-- ---------- Accesos rapidos ---------- --%>
        <asp:Panel ID="PnlAccesos" runat="server" CssClass="col-lg-6">
            <h3 class="h6 text-uppercase text-muted fw-semibold text-center mb-3">
                <asp:Label runat="server" Text="Accesos rápidos" data-i18n="DASHBOARD_LBL_ACCESOS" />
            </h3>
            <asp:ListView ID="LvAccesos" runat="server" EnableViewState="false">
                <LayoutTemplate>
                    <div class="row g-2 justify-content-center">
                        <asp:PlaceHolder ID="itemPlaceholder" runat="server" />
                    </div>
                </LayoutTemplate>
                <ItemTemplate>
                    <asp:Panel runat="server" CssClass='<%# ClaseColumnaAcceso %>'>
                        <asp:HyperLink runat="server" NavigateUrl='<%# Eval("Url") %>' CssClass="card acceso-rapido h-100 text-center text-decoration-none">
                            <div class="card-body py-3">
                                <div class="mb-1">
                                    <asp:Image runat="server" ImageUrl='<%# "~/Content/iconos/" + Eval("Icono") + ".svg" %>' Width="22" Height="22" GenerateEmptyAlternateText="true" />
                                </div>
                                <div class="small fw-semibold"><asp:Literal runat="server" Mode="Encode" Text='<%# Eval("Titulo") %>' /></div>
                            </div>
                        </asp:HyperLink>
                    </asp:Panel>
                </ItemTemplate>
            </asp:ListView>
        </asp:Panel>

        <%-- ---------- Actividad reciente (VER_BITACORA) ---------- --%>
        <asp:Panel ID="PnlActividad" runat="server" CssClass="col-lg-6">
            <h3 class="h6 text-uppercase text-muted fw-semibold text-center mb-3">
                <asp:Label runat="server" Text="Actividad reciente" data-i18n="DASHBOARD_LBL_ACTIVIDAD" />
            </h3>
            <div class="card">
                <asp:ListView ID="LvActividad" runat="server" EnableViewState="false">
                    <LayoutTemplate>
                        <ul class="list-group list-group-flush small">
                            <asp:PlaceHolder ID="itemPlaceholder" runat="server" />
                        </ul>
                    </LayoutTemplate>
                    <ItemTemplate>
                        <li class="list-group-item d-flex justify-content-between align-items-center gap-2">
                            <span class="text-truncate">
                                <strong><asp:Literal runat="server" Mode="Encode" Text='<%# TEnum(Eval("TipoEvento")) %>' /></strong>
                                <span class="text-muted">· <asp:Literal runat="server" Mode="Encode" Text='<%# TModulo(Eval("Modulo")) %>' /><asp:Literal runat="server" Mode="Encode" Text='<%# ConUsuario(Eval("NombreUsuario")) %>' /></span>
                            </span>
                            <span class="text-muted text-nowrap"><asp:Literal runat="server" Mode="Encode" Text='<%# ((DateTime)Eval("Fecha")).ToString(FormatoFechaHora) %>' /></span>
                        </li>
                    </ItemTemplate>
                </asp:ListView>
                <div class="card-footer text-center bg-white">
                    <asp:HyperLink runat="server" NavigateUrl="~/Bitacora.aspx" CssClass="small" Text="Ver bitácora completa" data-i18n="DASHBOARD_BTN_VER_BITACORA" />
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
