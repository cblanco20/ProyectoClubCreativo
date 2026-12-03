/* Tooltips globales para controles que solo tienen icono.
   Uso: agregar data-tooltip="Texto" al botón o enlace. */
(function () {
    'use strict';

    var tip = null;
    var actual = null;

    function crear() {
        tip = document.createElement('div');
        tip.className = 'tooltip-club';
        tip.setAttribute('role', 'tooltip');
        document.body.appendChild(tip);
    }

    function ocultar() {
        if (tip) { tip.classList.remove('visible'); }
        actual = null;
    }

    function mostrar(el) {
        var texto = el.getAttribute('data-tooltip');
        if (!texto) { return; }
        if (!tip) { crear(); }

        actual = el;
        tip.textContent = texto;
        tip.style.left = '0px';
        tip.style.top = '0px';
        tip.classList.add('visible');

        var r = el.getBoundingClientRect();
        var t = tip.getBoundingClientRect();
        var margen = 8;

        var izq = r.left + r.width / 2 - t.width / 2;
        izq = Math.max(margen, Math.min(izq, window.innerWidth - t.width - margen));

        var arriba = r.top - t.height - 8;
        if (arriba < margen) { arriba = r.bottom + 8; }

        tip.style.left = izq + 'px';
        tip.style.top = arriba + 'px';
    }

    function objetivo(e) {
        return e.target && e.target.closest ? e.target.closest('[data-tooltip]') : null;
    }

    document.addEventListener('mouseover', function (e) {
        var el = objetivo(e);
        if (el && el !== actual) { mostrar(el); }
    });
    document.addEventListener('mouseout', function (e) {
        var el = objetivo(e);
        if (el && !el.contains(e.relatedTarget)) { ocultar(); }
    });
    document.addEventListener('focusin', function (e) {
        var el = objetivo(e);
        if (el) { mostrar(el); }
    });
    document.addEventListener('focusout', ocultar);
    document.addEventListener('click', ocultar, true);
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { ocultar(); }
    });
    window.addEventListener('scroll', ocultar, true);
    window.addEventListener('resize', ocultar);
})();