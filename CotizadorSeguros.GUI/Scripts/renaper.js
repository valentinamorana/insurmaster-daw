// A-01: "Consultar RENAPER" sin recargar la pagina (Clientes.aspx). Llama a
// Renaper.ashx con fetch (POST, mismo patron que chatbot.js) y completa nombre,
// apellido y fecha de nacimiento. Todo se escribe con textContent o value, nunca
// como HTML. El estado va en una region aria-live="polite" (LblRenaper).
//
// Fallback: sin fetch el boton hace el postback de siempre; si la consulta falla
// por la red o la sesion vencio, tambien (el servidor resuelve o manda al login).
// Lo que diga esta consulta no valida al cliente: al guardar, la BO vuelve a
// consultar el DNI.
(function () {
    'use strict';

    var boton = document.querySelector('[data-renaper-url]');
    if (!boton || !window.fetch || !window.URLSearchParams) return;

    function campo(atributo) { return document.getElementById(boton.getAttribute(atributo)); }

    var dni = campo('data-renaper-dni');
    var nombre = campo('data-renaper-nombre');
    var apellido = campo('data-renaper-apellido');
    var fecha = campo('data-renaper-fecha');
    var estado = campo('data-renaper-estado');
    if (!dni || !estado) return;

    var url = boton.getAttribute('data-renaper-url');
    var txtConsultando = boton.getAttribute('data-txt-consultando');
    var txtSinDni = boton.getAttribute('data-txt-sin-dni');
    var txtError = boton.getAttribute('data-txt-error');
    var textoBoton = boton.value;
    var postback = false;

    var clases = {
        Verificada: 'text-success',
        Fallecido: 'text-danger',
        NoEncontrada: 'text-danger',
        SinServicio: 'text-warning'
    };

    function mostrar(texto, clase) {
        estado.className = 'small ' + (clase || 'text-muted');
        estado.textContent = texto || '';
    }

    function ocupado(si) {
        boton.disabled = si;
        boton.value = si ? txtConsultando : textoBoton;
        boton.classList.toggle('consultando', si);
        if (si) boton.setAttribute('aria-busy', 'true');
        else boton.removeAttribute('aria-busy');
    }

    // Vuelve al postback de siempre (BtnRenaper_Click).
    function hacerPostback() {
        postback = true;
        ocupado(false);
        boton.click();
    }

    function completar(r) {
        if (!r.encontrado) return;
        if (nombre) nombre.value = r.nombre || '';
        if (apellido) apellido.value = r.apellido || '';
        if (fecha) fecha.value = r.fechaNacimientoCampo || '';
    }

    boton.addEventListener('click', function (e) {
        if (postback) { postback = false; return; }
        e.preventDefault();
        if (boton.disabled) return;

        var valor = dni.value.trim();
        if (!valor) { mostrar(txtSinDni, 'text-muted'); dni.focus(); return; }

        ocupado(true);
        mostrar(txtConsultando, 'text-muted');
        var cuerpo = new URLSearchParams();
        cuerpo.append('dni', valor);

        fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            body: cuerpo
        }).then(function (resp) {
            // Sesion vencida o sistema en mantenimiento: el postback lleva al login
            // o a Mantenimiento.aspx.
            if (resp.status === 401 || resp.status === 503) { hacerPostback(); return; }
            return resp.json().then(function (r) {
                ocupado(false);
                if (!resp.ok || r.error) { mostrar(r.mensaje || txtError, 'text-danger'); return; }
                completar(r);
                mostrar(r.mensaje, clases[r.estado] || 'text-warning');
            });
        }).catch(function () {
            // Red caida o respuesta que no es JSON: se intenta por postback.
            hacerPostback();
        });
    });
})();
