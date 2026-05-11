<%@ Page Title="Mapa de Riesgo" Language="C#" MasterPageFile="~/Site.Master" CodeBehind="MapaRiesgo.aspx.cs" Inherits="CotizadorSeguros.GUI.MapaRiesgo" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"
          integrity="sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY=" crossorigin="" />

    <h2 class="mb-3">Mapa de Riesgo por Zona</h2>
    <p class="text-muted">Cada zona se colorea segun el multiplicador del factor de riesgo (verde = descuento, rojo = recargo). Pasa el mouse para ver el detalle.</p>

    <div class="row g-3">
        <div class="col-md-9">
            <div class="card">
                <div class="card-body p-0">
                    <div id="map" style="height: 600px; width: 100%; border-radius: 0.375rem;"></div>
                </div>
            </div>
        </div>
        <div class="col-md-3">
            <div class="card">
                <div class="card-header"><h5 class="card-title mb-0">Zonas</h5></div>
                <div class="card-body p-0">
                    <ul id="leyendaZonas" class="list-group list-group-flush small"></ul>
                </div>
            </div>
            <div class="card mt-3">
                <div class="card-body small text-muted">
                    Los multiplicadores se administran desde <a href="FactoresRiesgo.aspx">Factores de Riesgo</a> (tipo Zona).
                    Si agregas zonas nuevas alli, las vas a ver en la leyenda pero quizas no tengan poligono asignado en el mapa.
                </div>
            </div>
        </div>
    </div>

    <script>
        // Data inyectada desde el code-behind
        window.__zonasData = <%= ZonasJson %>;
    </script>

    <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"
            integrity="sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=" crossorigin=""></script>

    <script>
        (function () {
            var data = window.__zonasData || { zonas: {}, geojson: {} };

            function colorPorMultiplicador(m) {
                if (m == null) return '#9ca3af';     // gris
                if (m < 0.95)  return '#16a34a';     // verde fuerte
                if (m < 1.0)   return '#84cc16';     // verde claro
                if (m <= 1.05) return '#facc15';     // amarillo
                if (m <= 1.20) return '#f97316';     // naranja
                return '#dc2626';                     // rojo
            }

            function styleFeature(feature) {
                var clave = feature.properties.zona;
                var info = data.zonas[clave] || {};
                return {
                    fillColor: colorPorMultiplicador(info.multiplicador),
                    weight: 2,
                    opacity: 1,
                    color: 'white',
                    dashArray: '3',
                    fillOpacity: 0.6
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

            var map = L.map('map').setView([-38.0, -63.0], 4); // centrado en Argentina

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

            // Leyenda
            var lista = document.getElementById('leyendaZonas');
            Object.keys(data.zonas).sort().forEach(function (clave) {
                var info = data.zonas[clave];
                var li = document.createElement('li');
                li.className = 'list-group-item d-flex justify-content-between align-items-center';
                var color = colorPorMultiplicador(info.multiplicador);
                var conPoligono = info.tienePoligono;
                var mult = info.multiplicador != null ? info.multiplicador.toFixed(2) + 'x' : '-';
                li.innerHTML = '<span><span style="display:inline-block;width:14px;height:14px;background:' + color
                             + ';border:1px solid #ccc;margin-right:8px;vertical-align:middle;"></span>'
                             + clave + (conPoligono ? '' : ' <small class="text-muted">(sin poligono)</small>')
                             + '</span>'
                             + '<span><span class="badge bg-secondary me-1">' + (info.clientes || 0) + '</span>'
                             + '<span class="badge bg-dark">' + mult + '</span></span>';
                lista.appendChild(li);
            });
        })();
    </script>
</asp:Content>
