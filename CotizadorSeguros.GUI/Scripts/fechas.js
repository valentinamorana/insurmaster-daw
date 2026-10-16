// Campos de fecha en formato AAAA/MM/DD (input con data-fecha="true").
// El <input type="date"> nativo muestra la fecha en el formato del navegador
// (mm/dd/aaaa en uno en ingles), asi que el campo es de texto: mientras se
// escribe se agregan las barras, y un boton abre el calendario nativo de un
// input de fecha oculto y copia la fecha elegida en AAAA/MM/DD.
(function () {
    'use strict';

    var ICONO = '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" viewBox="0 0 16 16" aria-hidden="true">' +
        '<path d="M3.5 0a.5.5 0 0 1 .5.5V1h8V.5a.5.5 0 0 1 1 0V1h1a2 2 0 0 1 2 2v11a2 2 0 0 1-2 2H2a2 2 0 0 1-2-2V3a2 2 0 0 1 2-2h1V.5a.5.5 0 0 1 .5-.5M1 4v10a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V4z"/></svg>';

    function formatear(texto) {
        var d = texto.replace(/\D/g, '').slice(0, 8);
        var salida = d.slice(0, 4);
        if (d.length > 4) salida += '/' + d.slice(4, 6);
        if (d.length > 6) salida += '/' + d.slice(6, 8);
        return salida;
    }

    function preparar(campo) {
        campo.addEventListener('input', function (e) {
            // Al borrar no se reacomoda: dejaria la barra y no se podria borrar.
            if (e.inputType && e.inputType.indexOf('delete') === 0) return;
            campo.value = formatear(campo.value);
        });

        var oculto = document.createElement('input');
        oculto.type = 'date';
        oculto.className = 'fecha-selector';
        oculto.tabIndex = -1;
        oculto.setAttribute('aria-hidden', 'true');

        var boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'btn btn-outline-secondary';
        boton.title = document.body.getAttribute('data-txt-calendario') || '';
        boton.setAttribute('aria-label', boton.title);
        boton.innerHTML = ICONO;

        var grupo = document.createElement('div');
        grupo.className = 'input-group' + (campo.classList.contains('form-control-sm') ? ' input-group-sm' : '');
        campo.parentNode.insertBefore(grupo, campo);
        grupo.appendChild(campo);
        grupo.appendChild(boton);
        grupo.appendChild(oculto);

        boton.addEventListener('click', function () {
            oculto.value = /^\d{4}\/\d{2}\/\d{2}$/.test(campo.value) ? campo.value.replace(/\//g, '-') : '';
            if (typeof oculto.showPicker === 'function') {
                try { oculto.showPicker(); return; } catch (ex) { /* sigue abajo */ }
            }
            oculto.focus();
            oculto.click();
        });

        oculto.addEventListener('change', function () {
            if (!oculto.value) return;
            campo.value = oculto.value.replace(/-/g, '/');
            campo.dispatchEvent(new Event('change', { bubbles: true }));
            campo.focus();
        });
    }

    var campos = document.querySelectorAll('input[data-fecha]');
    for (var i = 0; i < campos.length; i++) preparar(campos[i]);
})();
