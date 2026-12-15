<%@ Page Title="Factores de Riesgo" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="FactoresRiesgo.aspx.cs" Inherits="CotizadorSeguros.GUI.FactoresRiesgo" ClaveTitulo="FACTORES_TIT" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:HiddenField ID="HfTipoActivo" runat="server" Value="Edad" />
    <asp:HiddenField ID="HfId" runat="server" Value="0" />
    <asp:HiddenField ID="HfVersion" runat="server" />

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h2 class="mb-0"><asp:Label runat="server" Text="Factores de riesgo" data-i18n="FACTORES_TIT" /></h2>
            <small class="text-muted"><asp:Label runat="server" Text="Multiplicadores que ajustan la prima" data-i18n="FACTORES_SUB" /></small>
        </div>
        <asp:Button ID="BtnNuevo" runat="server" Text="Nuevo factor" data-i18n="FACTORES_BTN_NUEVO" CssClass="btn btn-primary"
            CausesValidation="false" OnClick="BtnNuevo_Click" />
    </div>

    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" EnableViewState="false" CssClass="alert"></asp:Panel>

    <ul class="nav nav-pills mb-3" id="tabsFactor">
        <li class="nav-item">
            <asp:LinkButton ID="TabEdad" runat="server" CssClass="nav-link" Text="Edad" data-i18n="FACTORES_LBL_EDAD"
                CommandArgument="Edad" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabZona" runat="server" CssClass="nav-link" Text="Zona" data-i18n="FACTORES_LBL_ZONA"
                CommandArgument="Zona" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabAntig" runat="server" CssClass="nav-link" Text="Antiguedad Vehiculo" data-i18n="FACTORES_LBL_ANTIGUEDAD"
                CommandArgument="AntiguedadVehiculo" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabTipoVeh" runat="server" CssClass="nav-link" Text="Tipo Vehiculo" data-i18n="FACTORES_LBL_TIPO_VEHICULO"
                CommandArgument="TipoVehiculo" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabAntec" runat="server" CssClass="nav-link" Text="Antecedentes" data-i18n="FACTORES_LBL_ANTECEDENTES"
                CommandArgument="Antecedentes" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabHist" runat="server" CssClass="nav-link" Text="Historial" data-i18n="FACTORES_LBL_HISTORIAL"
                CommandArgument="Historial" OnClick="Tab_Click" CausesValidation="false" />
        </li>
    </ul>

    <div class="card">
        <div class="card-header">
            <div class="d-flex flex-wrap justify-content-between align-items-center gap-2">
                <h3 class="h6 card-title mb-0 text-muted"><asp:Literal ID="LitTipoGrilla" runat="server" /></h3>
                <small class="text-muted"><asp:Literal ID="LitTotal" runat="server" /></small>
            </div>
            <%-- Filtro de texto dentro del tipo elegido (los tabs ya filtran por tipo) --%>
            <asp:Panel ID="PanelFiltros" runat="server" DefaultButton="BtnBuscar" CssClass="row g-2 align-items-end mt-1">
                <div class="col-md-8">
                    <asp:Label runat="server" AssociatedControlID="TxtBuscar" CssClass="form-label small mb-1" Text="Buscar" data-i18n="LBL_BUSCAR" />
                    <asp:TextBox ID="TxtBuscar" runat="server" CssClass="form-control form-control-sm"
                        placeholder="Clave o descripción" data-i18n-placeholder="FACTORES_PH_BUSCAR" />
                </div>
                <div class="col-md-4 d-flex gap-2">
                    <asp:Button ID="BtnBuscar" runat="server" Text="Buscar" data-i18n="BTN_BUSCAR" CssClass="btn btn-sm btn-outline-primary"
                        CausesValidation="false" OnClick="BtnBuscar_Click" />
                    <asp:Button ID="BtnLimpiar" runat="server" Text="Limpiar" data-i18n="BTN_LIMPIAR" CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false" OnClick="BtnLimpiar_Click" />
                </div>
            </asp:Panel>
        </div>
        <div class="card-body p-0 table-responsive">
            <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false"
                          CssClass="table table-striped table-hover align-middle mb-0"
                          DataKeyNames="Id" OnRowCommand="Grid_RowCommand"
                          AllowPaging="true" PageSize="10" OnPageIndexChanging="Grid_PageIndexChanging"
                          PagerStyle-CssClass="p-2" PagerSettings-Mode="NumericFirstLast">
                <Columns>
                    <asp:BoundField DataField="Clave" HeaderText="Clave" AccessibleHeaderText="FACTORES_COL_CLAVE" />
                    <asp:BoundField DataField="Multiplicador" HeaderText="Mult" AccessibleHeaderText="FACTORES_COL_MULT" DataFormatString="{0:N4}" />
                    <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" AccessibleHeaderText="COL_DESCRIPCION" />
                    <asp:TemplateField HeaderText="">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary"
                                CommandName="Editar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Editar" data-i18n="BTN_EDITAR" />
                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger"
                                CommandName="Eliminar" CausesValidation="false" CommandArgument='<%# Eval("Id") %>' Text="Baja" data-i18n="BTN_BAJA"
                                OnClientClick='<%# ConfirmarBaja(Eval("Clave")) %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
                <EmptyDataTemplate><div class="p-3 text-muted"><asp:Label runat="server" Text="Sin factores registrados para este tipo." data-i18n="FACTORES_VACIO" /></div></EmptyDataTemplate>
            </asp:GridView>
        </div>
    </div>

    <%-- ---------- Alta y edicion ---------- --%>
    <div class="modal fade" id="modalFactor" tabindex="-1" aria-labelledby="tituloModal" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h2 class="h5 modal-title"><asp:Label ID="tituloModal" runat="server" ClientIDMode="Static" Text="Nuevo factor" data-i18n="FACTORES_TIT_NUEVO" /></h2>
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn-close" data-bs-dismiss="modal" aria-label="Cerrar" data-i18n-aria="BTN_CERRAR" />
                </div>
                <div class="modal-body">
                    <asp:Panel ID="PanelErrorModal" runat="server" Visible="false" EnableViewState="false" CssClass="alert alert-danger py-2"></asp:Panel>
                    <p class="text-muted small"><asp:Literal ID="LitTipoFormulario" runat="server" /></p>
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtClave" CssClass="form-label" Text="Clave" data-i18n="FACTORES_COL_CLAVE" />
                        <asp:TextBox ID="TxtClave" runat="server" MaxLength="50" CssClass="form-control" />
                        <small class="text-muted d-block"><asp:Literal ID="LitHintClave" runat="server" /></small>
                        <asp:RequiredFieldValidator ID="RfvClave" runat="server" ControlToValidate="TxtClave"
                            ErrorMessage="Ingresá una clave" data-i18n="FACTORES_VAL_CLAVE" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                    </div>
                    <div class="mb-3">
                        <asp:Label runat="server" AssociatedControlID="TxtMult" CssClass="form-label" Text="Multiplicador" data-i18n="FACTORES_LBL_MULTIPLICADOR" />
                        <asp:TextBox ID="TxtMult" runat="server" CssClass="form-control" TextMode="Number" step="0.0001" />
                        <asp:RequiredFieldValidator ID="RfvMult" runat="server" ControlToValidate="TxtMult"
                            ErrorMessage="Ingresá un multiplicador" data-i18n="FACTORES_VAL_MULT" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:RegularExpressionValidator ID="CvMult" runat="server" ControlToValidate="TxtMult" ValidationExpression="^\s*[0-9]{1,12}([.,][0-9]{1,4})?\s*$"
                            ErrorMessage="Debe ser un número válido" data-i18n="FACTORES_VAL_NUMERO" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:CustomValidator ID="RvMult" runat="server" ControlToValidate="TxtMult" OnServerValidate="ValidarRangoDecimal" data-min="0.0001" data-max="9999.9999"
                            ErrorMessage="Fuera de rango" data-i18n="FACTORES_VAL_RANGO" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:RegularExpressionValidator ID="RevMult" runat="server" ControlToValidate="TxtMult"
                            ValidationExpression="^[0-9]+([.,][0-9]{1,4})?$"
                            ErrorMessage="Máximo 4 decimales" data-i18n="FACTORES_VAL_DECIMALES" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                    </div>
                    <div class="mb-0">
                        <asp:Label runat="server" AssociatedControlID="TxtDesc" CssClass="form-label" Text="Descripción" data-i18n="COL_DESCRIPCION" />
                        <asp:TextBox ID="TxtDesc" runat="server" MaxLength="500" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevDesc" runat="server" ControlToValidate="TxtDesc"
                            ValidationExpression="^[\s\S]{0,500}$"
                            ErrorMessage="Máximo 500 caracteres" data-i18n="FACTORES_VAL_DESC_LARGO" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                    </div>
                </div>
                <div class="modal-footer">
                    <asp:HyperLink runat="server" NavigateUrl="#" CssClass="btn btn-link text-secondary text-decoration-none" data-bs-dismiss="modal" Text="Cancelar" data-i18n="BTN_CANCELAR" />
                    <asp:Button ID="BtnGuardar" runat="server" Text="Crear factor" data-i18n="FACTORES_BTN_CREAR" CssClass="btn btn-primary"
                        OnClick="BtnGuardar_Click" ValidationGroup="FactorForm" />
                </div>
            </div>
        </div>
    </div>

    <asp:Panel ID="PanelMapa" runat="server" Visible="false" CssClass="card mt-3">
        <div class="card-header">
            <h3 class="h5 card-title mb-0"><asp:Label runat="server" Text="Mapa de Zonas" data-i18n="FACTORES_TIT_MAPA" /></h3>
        </div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-9">
                    <div id="map" style="height: 500px; width: 100%; border-radius: 0.375rem;"></div>
                </div>
                <div class="col-md-3">
                    <div class="card">
                        <div class="card-header"><h3 class="h6 mb-0"><asp:Label runat="server" Text="Leyenda" data-i18n="FACTORES_LBL_LEYENDA" /></h3></div>
                        <div class="card-body p-0 table-responsive">
                            <ul id="leyendaZonas" class="list-group list-group-flush small"></ul>
                        </div>
                    </div>
                    <%-- A escala pais CABA y GBA son demasiado chicas para verse: un
                         segundo mapa fijo sobre el AMBA las muestra con su color. --%>
                    <div class="card mt-3">
                        <div class="card-header"><h3 class="h6 mb-0"><asp:Label runat="server" Text="Detalle: CABA y GBA" data-i18n="FACTORES_LBL_MAPA_AMBA" /></h3></div>
                        <div id="mapAmba" style="height: 230px; width: 100%;"></div>
                    </div>
                </div>
            </div>
        </div>
    </asp:Panel>

    <%-- Assets de Leaflet, se renderizan solo cuando se necesitan --%>
    <asp:Panel ID="PanelLeafletAssets" runat="server" Visible="false">
        <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"
              integrity="sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY=" crossorigin="" />

        <script>
            window.__zonasData = <%= ZonasJson %>;
        </script>

        <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"
                integrity="sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=" crossorigin=""></script>

        <script>
            (function () {
                var data = window.__zonasData || { zonas: {}, geojson: {} };

                // Las claves de zona las carga el ABM: se escapan antes de armar HTML.
                function esc(s) {
                    return String(s).replace(/[&<>"']/g, function (c) {
                        return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
                    });
                }
                function colorPorMultiplicador(m) {
                    if (m == null) return '#9ca3af';
                    if (m < 0.95)  return '#16a34a';
                    if (m < 1.0)   return '#84cc16';
                    if (m <= 1.05) return '#facc15';
                    if (m <= 1.20) return '#f97316';
                    return '#dc2626';
                }
                function styleFeature(feature) {
                    var info = data.zonas[feature.properties.zona] || {};
                    return {
                        fillColor: colorPorMultiplicador(info.multiplicador),
                        weight: 2, opacity: 1, color: 'white', dashArray: '3', fillOpacity: 0.6
                    };
                }
                function popup(feature) {
                    var clave = feature.properties.zona;
                    var info = data.zonas[clave] || {};
                    var mult = info.multiplicador != null ? info.multiplicador.toFixed(2) + 'x' : esc('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_SIN_FACTOR")) %>');
                    var clientes = info.clientes != null ? info.clientes : 0;
                    return '<strong>' + esc(clave) + '</strong><br>'
                         + esc('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_MAPA_MULT")) %>') + ' <strong>' + mult + '</strong><br>'
                         + esc('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_MAPA_CLIENTES")) %>') + ' <strong>' + clientes + '</strong>';
                }

                var map = L.map('map').setView([-38.0, -63.0], 4);
                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 19,
                    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
                }).addTo(map);

                var capa = L.geoJSON(data.geojson, {
                    style: styleFeature,
                    onEachFeature: function (feature, layer) {
                        layer.bindTooltip(popup(feature), { sticky: true });
                        layer.on('mouseover', function () { layer.setStyle({ weight: 4, fillOpacity: 0.8 }); });
                        layer.on('mouseout', function () { capa.resetStyle(layer); });
                    }
                }).addTo(map);

                if (capa.getLayers().length > 0) {
                    map.fitBounds(capa.getBounds(), { padding: [20, 20] });
                }

                // Mapa del AMBA: mismas zonas, encuadrado en CABA + GBA. En el mapa del
                // pais se marca con un recuadro que zona muestra.
                var ambaBounds = null;
                capa.eachLayer(function (layer) {
                    var z = layer.feature.properties.zona;
                    if (z === 'CABA' || z === 'GBA') ambaBounds = ambaBounds ? ambaBounds.extend(layer.getBounds()) : L.latLngBounds(layer.getBounds().getSouthWest(), layer.getBounds().getNorthEast());
                });
                if (ambaBounds && document.getElementById('mapAmba')) {
                    var mapAmba = L.map('mapAmba', { zoomControl: false, attributionControl: false, scrollWheelZoom: false });
                    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 19 }).addTo(mapAmba);
                    var capaAmba = L.geoJSON(data.geojson, {
                        style: styleFeature,
                        onEachFeature: function (feature, layer) {
                            layer.bindTooltip(popup(feature), { sticky: true });
                            layer.on('mouseover', function () { layer.setStyle({ weight: 4, fillOpacity: 0.8 }); });
                            layer.on('mouseout', function () { capaAmba.resetStyle(layer); });
                        }
                    }).addTo(mapAmba);
                    mapAmba.fitBounds(ambaBounds, { padding: [8, 8] });
                    L.rectangle(ambaBounds.pad(0.6), { color: '#22262b', weight: 1.5, dashArray: '4', fill: false, interactive: false }).addTo(map);
                }

                // Leyenda en dos grupos: las zonas que se dibujan en el mapa y las que no
                // tienen un area geografica (RURAL, o cualquier zona nueva del ABM sin
                // poligono). Esas se asignan por tipo de lugar, no por ubicacion.
                var lista = document.getElementById('leyendaZonas');
                function itemZona(clave) {
                    var info = data.zonas[clave];
                    var li = document.createElement('li');
                    li.className = 'list-group-item d-flex justify-content-between align-items-center';
                    var color = colorPorMultiplicador(info.multiplicador);
                    var mult = info.multiplicador != null ? info.multiplicador.toFixed(2) + 'x' : '-';
                    var muestra = info.tienePoligono
                        ? '<span class="zona-muestra" style="background:' + color + ';"></span>'
                        : '<span class="zona-muestra zona-muestra-sin-area" style="border-color:' + color + ';"></span>';
                    li.innerHTML = '<span>' + muestra + esc(clave) + '</span>'
                                 + '<span><span class="badge bg-secondary me-1" title="' + esc('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_MAPA_CLIENTES")) %>') + '">' + (info.clientes || 0) + '</span>'
                                 + '<span class="badge bg-dark" title="' + esc('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_MAPA_MULT")) %>') + '">' + mult + '</span></span>';
                    return li;
                }
                function titulo(texto, nota) {
                    var li = document.createElement('li');
                    li.className = 'list-group-item bg-light py-1';
                    li.innerHTML = '<span class="fw-semibold text-uppercase text-muted" style="font-size:.75rem;">' + esc(texto) + '</span>'
                                 + (nota ? '<div class="text-muted" style="font-size:.75rem;">' + esc(nota) + '</div>' : '');
                    return li;
                }
                var claves = Object.keys(data.zonas).sort();
                var conArea = claves.filter(function (k) { return data.zonas[k].tienePoligono; });
                var sinArea = claves.filter(function (k) { return !data.zonas[k].tienePoligono; });
                if (conArea.length) {
                    lista.appendChild(titulo('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_ZONAS_EN_MAPA")) %>'));
                    conArea.forEach(function (k) { lista.appendChild(itemZona(k)); });
                }
                if (sinArea.length) {
                    lista.appendChild(titulo('<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_LBL_ZONAS_SIN_AREA")) %>', '<%= HttpUtility.JavaScriptStringEncode(T("FACTORES_AYUDA_ZONAS_SIN_AREA")) %>'));
                    sinArea.forEach(function (k) { lista.appendChild(itemZona(k)); });
                }
            })();
        </script>
    </asp:Panel>
</asp:Content>
