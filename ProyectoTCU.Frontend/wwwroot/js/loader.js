// Loader global de la plataforma.
// - Al navegar: muestra el overlay al hacer clic en enlaces internos.
// - En formularios (crear / actualizar / eliminar / búsqueda): muestra el overlay
//   y pone un spinner en el botón de envío, evitando doble envío.
// Excluye descargas, enlaces externos, nueva pestaña, anclas y togglers de Bootstrap.
// Para desactivarlo en un enlace o formulario concreto: atributo data-no-loader.
(function () {
    'use strict';

    var loader = document.getElementById('app-loader');
    if (!loader) return;

    var temporizador = null;
    // Endpoints que entregan archivos (no navegan): no deben dejar el loader pegado.
    var RUTAS_DESCARGA = /\/(recursos\/descargar|contenido\/(pdf|portada))\b/i;

    function mostrar() {
        loader.classList.add('is-active');
        loader.setAttribute('aria-hidden', 'false');
        // Red de seguridad: si la navegación no ocurre, el overlay se oculta solo.
        clearTimeout(temporizador);
        temporizador = setTimeout(ocultar, 8000);
    }

    function ocultar() {
        clearTimeout(temporizador);
        loader.classList.remove('is-active');
        loader.setAttribute('aria-hidden', 'true');
    }

    function esEnlaceNavegable(a) {
        if (!a) return false;
        if (a.hasAttribute('data-no-loader')) return false;
        if (a.hasAttribute('download')) return false;
        if (a.getAttribute('data-bs-toggle')) return false;     // dropdown, collapse, modal…
        if (a.target && a.target !== '_self') return false;     // nueva pestaña/ventana
        var href = a.getAttribute('href');
        if (!href || href.charAt(0) === '#') return false;
        if (/^(javascript:|mailto:|tel:)/i.test(href)) return false;
        var url;
        try { url = new URL(a.href, window.location.href); } catch (e) { return false; }
        if (url.origin !== window.location.origin) return false; // externo
        if (RUTAS_DESCARGA.test(url.pathname)) return false;     // descargas
        if (url.href === window.location.href) return false;     // misma URL (ancla)
        return true;
    }

    // Loader al navegar.
    document.addEventListener('click', function (e) {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        var a = e.target.closest ? e.target.closest('a') : null;
        if (esEnlaceNavegable(a)) mostrar();
    });

    // Loader en formularios (crear / actualizar / eliminar / búsqueda).
    document.addEventListener('submit', function (e) {
        // Validación de cliente (jQuery) o un confirm() cancelado ya hicieron preventDefault.
        if (e.defaultPrevented) return;
        var form = e.target;
        if (form.hasAttribute('data-no-loader')) return;

        var btn = e.submitter || form.querySelector('button[type="submit"], button:not([type])');
        if (btn && btn.tagName === 'BUTTON' && !btn.disabled) {
            if (!btn.hasAttribute('data-html-original')) btn.setAttribute('data-html-original', btn.innerHTML);
            var texto = btn.getAttribute('data-loading-text') || 'Procesando…';
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>' + texto;
            btn.disabled = true;
        }
        mostrar();
    });

    // Al volver con el botón atrás (bfcache): restablecer overlay y botones.
    window.addEventListener('pageshow', function () {
        ocultar();
        document.querySelectorAll('button[data-html-original]').forEach(function (b) {
            b.disabled = false;
            b.innerHTML = b.getAttribute('data-html-original');
            b.removeAttribute('data-html-original');
        });
    });
})();
