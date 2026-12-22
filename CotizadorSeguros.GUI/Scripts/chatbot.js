// Asistente de ayuda (RF-04): boton flotante del Site.Master que conversa con
// Chatbot.ashx. Todo lo que llega del servidor se muestra con textContent (nunca
// como HTML), asi que un texto con etiquetas se ve tal cual y no se ejecuta.
(function () {
    'use strict';

    var raiz = document.querySelector('.chatbot');
    if (!raiz || !window.fetch) return;

    var abrir = raiz.querySelector('.chatbot-abrir');
    var cerrar = raiz.querySelector('.chatbot-cerrar');
    var panel = raiz.querySelector('.chatbot-panel');
    var mensajes = raiz.querySelector('.chatbot-mensajes');
    var caja = raiz.querySelector('.chatbot-entrada input');
    var enviar = raiz.querySelector('.chatbot-enviar');
    var url = raiz.getAttribute('data-url');
    var txtVos = raiz.getAttribute('data-txt-vos');
    var txtAsistente = raiz.getAttribute('data-txt-asistente');
    var txtError = raiz.getAttribute('data-txt-error');
    var iniciado = false;
    var ocupado = false;

    function agregar(quien, texto, clase) {
        var burbuja = document.createElement('div');
        burbuja.className = 'chatbot-msg ' + clase;
        var autor = document.createElement('div');
        autor.className = 'chatbot-autor';
        autor.textContent = quien;
        var cuerpo = document.createElement('div');
        cuerpo.textContent = texto;
        burbuja.appendChild(autor);
        burbuja.appendChild(cuerpo);
        mensajes.appendChild(burbuja);
        mensajes.scrollTop = mensajes.scrollHeight;
        return burbuja;
    }

    // Sugerencias como botones: al tocarlas se envian como pregunta.
    function sugerir(burbuja, sugerencias) {
        if (!sugerencias || !sugerencias.length) return;
        var lista = document.createElement('div');
        lista.className = 'chatbot-sugerencias';
        sugerencias.forEach(function (s) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'btn btn-sm btn-outline-secondary';
            b.textContent = s;
            b.addEventListener('click', function () { preguntar(s); });
            lista.appendChild(b);
        });
        burbuja.appendChild(lista);
        mensajes.scrollTop = mensajes.scrollHeight;
    }

    function pedir(datos) {
        var cuerpo = new URLSearchParams();
        Object.keys(datos).forEach(function (k) { cuerpo.append(k, datos[k]); });
        return fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            body: cuerpo
        }).then(function (r) {
            return r.json().catch(function () { return { tipo: 'Error', texto: txtError, sugerencias: [] }; });
        }).catch(function () {
            return { tipo: 'Error', texto: txtError, sugerencias: [] };
        });
    }

    function responder(r) {
        var burbuja = agregar(txtAsistente, r.texto || txtError, r.tipo === 'Error' ? 'chatbot-error' : 'chatbot-asistente');
        sugerir(burbuja, r.sugerencias);
    }

    function preguntar(texto) {
        texto = (texto || '').trim();
        if (!texto || ocupado) return;
        ocupado = true;
        agregar(txtVos, texto, 'chatbot-usuario');
        caja.value = '';
        pedir({ mensaje: texto }).then(responder).then(function () { ocupado = false; caja.focus(); });
    }

    function mostrar(visible) {
        panel.hidden = !visible;
        abrir.setAttribute('aria-expanded', visible ? 'true' : 'false');
        if (visible) {
            caja.focus();
            if (!iniciado) {
                iniciado = true;
                pedir({ accion: 'inicio' }).then(responder);
            }
        } else {
            abrir.focus();
        }
    }

    abrir.addEventListener('click', function (e) { e.preventDefault(); mostrar(panel.hidden); });
    cerrar.addEventListener('click', function (e) { e.preventDefault(); mostrar(false); });
    enviar.addEventListener('click', function (e) { e.preventDefault(); preguntar(caja.value); });
    // Enter envia la pregunta y no hace postback del formulario de la pagina.
    caja.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); preguntar(caja.value); }
    });
    panel.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { e.preventDefault(); mostrar(false); }
    });
    // La caja del asistente no viaja en los postbacks de la pagina.
    caja.removeAttribute('name');
})();
