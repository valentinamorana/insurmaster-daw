<%@ Page Title="Factores de Riesgo" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="FactoresRiesgo.aspx.cs" Inherits="CotizadorSeguros.GUI.FactoresRiesgo" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h2 class="mb-3">Factores de Riesgo</h2>
    <asp:Panel ID="PanelMensaje" runat="server" Visible="false" CssClass="alert"></asp:Panel>

    <form runat="server">
    <asp:HiddenField ID="HfTipoActivo" runat="server" Value="Edad" />
    <asp:HiddenField ID="HfId" runat="server" Value="0" />

    <ul class="nav nav-pills mb-3" id="tabsFactor">
        <li class="nav-item">
            <asp:LinkButton ID="TabEdad" runat="server" CssClass="nav-link" Text="Edad"
                CommandArgument="Edad" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabZona" runat="server" CssClass="nav-link" Text="Zona"
                CommandArgument="Zona" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabAntig" runat="server" CssClass="nav-link" Text="Antiguedad Vehiculo"
                CommandArgument="AntiguedadVehiculo" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabTipoVeh" runat="server" CssClass="nav-link" Text="Tipo Vehiculo"
                CommandArgument="TipoVehiculo" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabAntec" runat="server" CssClass="nav-link" Text="Antecedentes"
                CommandArgument="Antecedentes" OnClick="Tab_Click" CausesValidation="false" />
        </li>
        <li class="nav-item">
            <asp:LinkButton ID="TabHist" runat="server" CssClass="nav-link" Text="Historial"
                CommandArgument="Historial" OnClick="Tab_Click" CausesValidation="false" />
        </li>
    </ul>

    <div class="row g-3">
        <div class="col-md-5">
            <div class="card">
                <div class="card-header">
                    <h5 class="card-title mb-0">
                        Nuevo / editar &mdash; <asp:Literal ID="LitTipoFormulario" runat="server" />
                    </h5>
                </div>
                <div class="card-body">
                    <div class="mb-3">
                        <label class="form-label">Clave</label>
                        <asp:TextBox ID="TxtClave" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator ID="RfvClave" runat="server" ControlToValidate="TxtClave"
                            ErrorMessage="Clave requerida" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <small class="text-muted d-block"><asp:Literal ID="LitHintClave" runat="server" /></small>
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Multiplicador</label>
                        <asp:TextBox ID="TxtMult" runat="server" CssClass="form-control" TextMode="Number" step="0.0001" />
                        <asp:RequiredFieldValidator ID="RfvMult" runat="server" ControlToValidate="TxtMult"
                            ErrorMessage="Multiplicador requerido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:CompareValidator ID="CvMult" runat="server" ControlToValidate="TxtMult"
                            Operator="DataTypeCheck" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Debe ser un numero valido" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:RangeValidator ID="RvMult" runat="server" ControlToValidate="TxtMult"
                            MinimumValue="0.0001" MaximumValue="9999.9999" Type="Double" CultureInvariantValues="true"
                            ErrorMessage="Fuera de rango" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                        <asp:RegularExpressionValidator ID="RevMult" runat="server" ControlToValidate="TxtMult"
                            ValidationExpression="^\d+(\.\d{1,4})?$"
                            ErrorMessage="Maximo 4 decimales" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Descripcion</label>
                        <asp:TextBox ID="TxtDesc" runat="server" CssClass="form-control" />
                        <asp:RegularExpressionValidator ID="RevDesc" runat="server" ControlToValidate="TxtDesc"
                            ValidationExpression="^[\s\S]{0,500}$"
                            ErrorMessage="Maximo 500 caracteres" CssClass="text-danger" Display="Dynamic"
                            ValidationGroup="FactorForm" />
                    </div>
                    <div class="d-flex gap-2">
                        <asp:Button ID="BtnGuardar" runat="server" Text="Guardar"
                            CssClass="btn btn-primary" OnClick="BtnGuardar_Click" ValidationGroup="FactorForm" />
                        <asp:Button ID="BtnCancelar" runat="server" Text="Cancelar"
                            CssClass="btn btn-secondary" CausesValidation="false" OnClick="BtnCancelar_Click" />
                    </div>
                </div>
            </div>
        </div>
        <div class="col-md-7">
            <div class="card">
                <div class="card-header">
                    <h5 class="card-title mb-0">
                        Factores &mdash; <asp:Literal ID="LitTipoGrilla" runat="server" />
                    </h5>
                </div>
                <div class="card-body p-0">
                    <asp:GridView ID="Grid" runat="server" AutoGenerateColumns="false"
                                  CssClass="table table-striped table-hover align-middle mb-0"
                                  DataKeyNames="Id" OnRowCommand="Grid_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Clave" HeaderText="Clave" />
                            <asp:BoundField DataField="Multiplicador" HeaderText="Mult" DataFormatString="{0:N4}" />
                            <asp:BoundField DataField="Descripcion" HeaderText="Descripcion" />
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-info text-white"
                                        CommandName="Editar" CommandArgument='<%# Eval("Id") %>' Text="Editar" />
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-danger"
                                        CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' Text="Baja"
                                        OnClientClick="return confirm('Dar de baja?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                        <EmptyDataTemplate><div class="p-3 text-muted">Sin factores registrados para este tipo.</div></EmptyDataTemplate>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </div>

    <asp:Panel ID="PanelMapa" runat="server" Visible="false" CssClass="card mt-3">
        <div class="card-header">
            <h5 class="card-title mb-0">Mapa de Zonas</h5>
        </div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-9">
                    <div id="map" style="height: 500px; width: 100%; border-radius: 0.375rem;"></div>
                </div>
                <div class="col-md-3">
                    <div class="card">
                        <div class="card-header"><h6 class="mb-0">Leyenda</h6></div>
                        <div class="card-body p-0">
                            <ul id="leyendaZonas" class="list-group list-group-flush small"></ul>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </asp:Panel>
    </form>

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
                    var mult = info.multiplicador != null ? info.multiplicador.toFixed(2) + 'x' : '(sin factor)';
                    var clientes = info.clientes != null ? info.clientes : 0;
                    return '<strong>' + clave + '</strong><br>'
                         + 'Multiplicador: <strong>' + mult + '</strong><br>'
                         + 'Clientes en zona: <strong>' + clientes + '</strong>';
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

                var lista = document.getElementById('leyendaZonas');
                Object.keys(data.zonas).sort().forEach(function (clave) {
                    var info = data.zonas[clave];
                    var li = document.createElement('li');
                    li.className = 'list-group-item d-flex justify-content-between align-items-center';
                    var color = colorPorMultiplicador(info.multiplicador);
                    var mult = info.multiplicador != null ? info.multiplicador.toFixed(2) + 'x' : '-';
                    li.innerHTML = '<span><span style="display:inline-block;width:14px;height:14px;background:' + color
                                 + ';border:1px solid #ccc;margin-right:8px;vertical-align:middle;"></span>'
                                 + clave + (info.tienePoligono ? '' : ' <small class="text-muted">(sin poligono)</small>')
                                 + '</span>'
                                 + '<span><span class="badge bg-secondary me-1">' + (info.clientes || 0) + '</span>'
                                 + '<span class="badge bg-dark">' + mult + '</span></span>';
                    lista.appendChild(li);
                });
            })();
        </script>
    </asp:Panel>
</asp:Content>
