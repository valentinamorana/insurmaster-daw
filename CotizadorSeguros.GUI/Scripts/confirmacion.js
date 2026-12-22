// D-04: confirmacion de acciones peligrosas en un modal, en vez de confirm().
// El boton trae en su onclick los textos ya traducidos (PaginaTraducible.ConfirmarAccion):
//   return window.imConfirmar ? imConfirmar(this, {...}) : confirm('...');
// La primera vez se cancela el click y se abre el modal; al confirmar se vuelve a
// hacer click en el mismo boton, que esta vez sigue con su postback (y con sus
// validadores). Una accion irreversible pide ademas tildar una casilla.
// Todo texto se pone con textContent: nunca se interpreta como HTML.
(function () {
    'use strict';

    var modal, instancia, pendiente, confirmado;

    function el(tag, clase, texto) {
        var e = document.createElement(tag);
        if (clase) e.className = clase;
        if (texto != null) e.textContent = texto;
        return e;
    }

    function crear() {
        if (modal) return;
        modal = el('div', 'modal fade');
        modal.id = 'imConfirmar';
        modal.tabIndex = -1;
        modal.setAttribute('aria-hidden', 'true');
        modal.setAttribute('aria-labelledby', 'imConfirmarTitulo');
        modal.innerHTML =
            '<div class="modal-dialog modal-dialog-centered"><div class="modal-content">' +
            '<div class="modal-header"><h2 class="h5 modal-title" id="imConfirmarTitulo"></h2></div>' +
            '<div class="modal-body">' +
            '<p class="confirmar-mensaje mb-2"></p>' +
            '<dl class="confirmar-detalle mb-2"></dl>' +
            '<p class="confirmar-consecuencia mb-2"></p>' +
            '<div class="form-check confirmar-casilla"><input class="form-check-input" type="checkbox" id="imConfirmarCasilla">' +
            '<label class="form-check-label" for="imConfirmarCasilla"></label></div>' +
            '</div>' +
            '<div class="modal-footer">' +
            '<button type="button" class="btn btn-outline-secondary confirmar-cancelar" data-bs-dismiss="modal"></button>' +
            '<button type="button" class="btn btn-outline-danger confirmar-aceptar"></button>' +
            '</div></div></div>';
        document.body.appendChild(modal);
        instancia = new bootstrap.Modal(modal);

        var casilla = modal.querySelector('#imConfirmarCasilla');
        var aceptar = modal.querySelector('.confirmar-aceptar');
        casilla.addEventListener('change', function () { aceptar.disabled = !casilla.checked; });
        aceptar.addEventListener('click', function () {
            confirmado = true;
            instancia.hide();
        });
        modal.addEventListener('hidden.bs.modal', function () {
            var boton = pendiente;
            pendiente = null;
            if (!boton) return;
            if (confirmado) {
                boton.setAttribute('data-im-confirmado', '1');
                boton.click();
            } else {
                boton.focus();
            }
        });
    }

    function llenar(o) {
        modal.querySelector('.modal-title').textContent = o.t || '';
        modal.querySelector('.confirmar-mensaje').textContent = o.m || '';

        var detalle = modal.querySelector('.confirmar-detalle');
        detalle.textContent = '';
        (o.d || []).forEach(function (par) {
            detalle.appendChild(el('dt', null, par[0]));
            detalle.appendChild(el('dd', null, par[1]));
        });
        detalle.hidden = !(o.d && o.d.length);

        var consecuencia = modal.querySelector('.confirmar-consecuencia');
        consecuencia.textContent = o.c || '';
        consecuencia.hidden = !o.c;

        var casilla = modal.querySelector('#imConfirmarCasilla');
        var bloque = modal.querySelector('.confirmar-casilla');
        casilla.checked = false;
        bloque.hidden = !o.i;
        modal.querySelector('.confirmar-casilla label').textContent = o.k || '';

        modal.querySelector('.confirmar-cancelar').textContent = o.x || '';
        var aceptar = modal.querySelector('.confirmar-aceptar');
        aceptar.textContent = o.b || '';
        aceptar.disabled = !!o.i;
    }

    window.imConfirmar = function (boton, o) {
        if (boton.getAttribute('data-im-confirmado') === '1') {
            boton.removeAttribute('data-im-confirmado');
            return true;
        }
        // Primero los validadores del boton (por ejemplo, el motivo de una
        // cancelacion): no tiene sentido confirmar algo que no se va a aceptar.
        if (o.g && typeof window.Page_ClientValidate === 'function' && !window.Page_ClientValidate(o.g)) return false;
        if (!window.bootstrap || !window.bootstrap.Modal) return window.confirm(o.m);

        crear();
        llenar(o);
        pendiente = boton;
        confirmado = false;
        instancia.show();
        return false;
    };

    // Botones que ya viven dentro de un modal propio (por ejemplo "Bloquear cuenta",
    // que pide el motivo): en vez de abrir un segundo modal encima, quedan
    // deshabilitados hasta tildar la casilla indicada en data-im-requiere.
    function enlazarCasillas() {
        var botones = document.querySelectorAll('[data-im-requiere]');
        Array.prototype.forEach.call(botones, function (boton) {
            var casilla = document.getElementById(boton.getAttribute('data-im-requiere'));
            if (!casilla) return;
            var actualizar = function () { boton.disabled = !casilla.checked; };
            casilla.addEventListener('change', actualizar);
            var dialogo = boton.closest('.modal');
            if (dialogo) dialogo.addEventListener('show.bs.modal', function () { casilla.checked = false; actualizar(); });
            actualizar();
        });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', enlazarCasillas);
    else enlazarCasillas();
})();
