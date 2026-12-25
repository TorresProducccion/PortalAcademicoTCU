// Modo claro / oscuro. Persiste la preferencia en localStorage (sobrevive al
// cambio de página, al cierre de sesión y al volver a ingresar en el mismo
// navegador). El tema se aplica temprano en el <head> (_TemaInstitucional) para
// evitar parpadeo; aquí solo se maneja el botón y se sincroniza el ícono.
(function () {
    'use strict';
    var KEY = 'tema-app';

    function temaActual() {
        return document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
    }

    function sincronizarIcono(tema) {
        document.querySelectorAll('[data-tema-icono]').forEach(function (i) {
            i.className = tema === 'dark' ? 'bi bi-sun' : 'bi bi-moon-stars';
        });
    }

    function aplicar(tema) {
        document.documentElement.setAttribute('data-bs-theme', tema);
        try { localStorage.setItem(KEY, tema); } catch (e) { }
        sincronizarIcono(tema);
    }

    document.addEventListener('DOMContentLoaded', function () {
        sincronizarIcono(temaActual());
        document.querySelectorAll('#btn-tema').forEach(function (btn) {
            btn.addEventListener('click', function () {
                aplicar(temaActual() === 'dark' ? 'light' : 'dark');
            });
        });
    });
})();
