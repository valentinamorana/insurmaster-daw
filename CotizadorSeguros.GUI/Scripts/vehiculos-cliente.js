// A-02: vehiculos del cliente sin recargar la pagina (Cotizar.aspx). Al cambiar el
// cliente pide sus vehiculos a VehiculosCliente.ashx (POST, mismo patron que
// chatbot.js) y arma la lista con el mismo marcado que el servidor: checkboxes
// "vehiculos" con el Id. Todo con textContent / value, nunca como HTML. Lo que pasa
// ("Cargando...", cuantos vehiculos, "sin vehiculos", error) se anuncia en una
// region aria-live.
//
// Fallback: sin fetch queda el AutoPostBack de siempre; si la consulta falla por la
// red o la sesion vencio, tambien. Al calcular, la BO vuelve a controlar que cada
// vehiculo elegido sea del cliente.
(function () {
    'use strict';

    var raiz = document.querySelector('[data-vehiculos-url]');
    if (!raiz || !window.fetch || !window.URLSearchParams) return;

    function porId(atributo) { return document.getElementById(raiz.getAttribute(atributo)); }

    var cliente = porId('data-cliente');
    var sinVehiculos = porId('data-sin-vehiculos');
    var link = porId('data-link-vehiculos');
    var lista = document.getElementById('listaVehiculos');
    var estado = document.getElementById('estadoVehiculos');
    if (!cliente || !lista || !estado) return;

    var url = raiz.getAttribute('data-vehiculos-url');
    var linkBase = raiz.getAttribute('data-link-base');
    var txtCargando = raiz.getAttribute('data-txt-cargando');
    var txtError = raiz.getAttribute('data-txt-error');

    // El AutoPostBack de ASP.NET queda guardado para el fallback.
    var postbackOriginal = cliente.onchange;
    cliente.onchange = null;
    cliente.removeAttribute('onchange');

    var pedidoActual = 0;

    function anunciar(texto, clase) {
        estado.className = 'small ' + (clase || 'text-muted');
        estado.textContent = texto || '';
    }

    function hacerPostback() {
        if (postbackOriginal) postbackOriginal.call(cliente);
        else if (cliente.form) cliente.form.submit();
    }

    function vaciar() {
        while (lista.firstChild) lista.removeChild(lista.firstChild);
        if (sinVehiculos) sinVehiculos.hidden = true;
    }

    function agregar(v) {
        var id = 'veh_' + v.id;
        var item = document.createElement('li');
        var caja = document.createElement('input');
        caja.type = 'checkbox';
        caja.name = 'vehiculos';
        caja.id = id;
        caja.value = String(v.id);
        var etiqueta = document.createElement('label');
        etiqueta.htmlFor = id;
        etiqueta.textContent = v.texto;
        item.appendChild(caja);
        item.appendChild(etiqueta);
        lista.appendChild(item);
    }

    function mostrar(clienteId, r) {
        vaciar();
        var vehiculos = r.vehiculos || [];
        vehiculos.forEach(agregar);
        if (!vehiculos.length && sinVehiculos) {
            if (link) link.href = linkBase + encodeURIComponent(clienteId);
            sinVehiculos.hidden = false;
        }
        anunciar(r.mensaje, vehiculos.length ? 'text-muted' : 'text-warning');
    }

    cliente.addEventListener('change', function () {
        var clienteId = cliente.value;
        var numero = ++pedidoActual;
        vaciar();
        // El resultado que estaba a la vista era de otro cliente.
        var resultado = porId('data-resultado');
        if (resultado) resultado.hidden = true;

        if (!clienteId || clienteId === '0') { anunciar(''); return; }

        anunciar(txtCargando, 'text-muted');
        lista.setAttribute('aria-busy', 'true');
        var cuerpo = new URLSearchParams();
        cuerpo.append('clienteId', clienteId);

        fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            body: cuerpo
        }).then(function (resp) {
            if (numero !== pedidoActual) return;   // ya se eligio otro cliente
            if (resp.status === 401 || resp.status === 503) { hacerPostback(); return; }
            return resp.json().then(function (r) {
                if (numero !== pedidoActual) return;
                lista.removeAttribute('aria-busy');
                if (!resp.ok || r.error) { anunciar(r.mensaje || txtError, 'text-danger'); return; }
                mostrar(clienteId, r);
            });
        }).catch(function () {
            if (numero !== pedidoActual) return;
            lista.removeAttribute('aria-busy');
            hacerPostback();
        });
    });
})();
