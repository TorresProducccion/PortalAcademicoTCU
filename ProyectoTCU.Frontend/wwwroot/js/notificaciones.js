// Notificaciones del sistema con SweetAlert2.
//  • Toasts para los mensajes del servidor (TempData Exito/Error/Advertencia/Info),
//    inyectados por el partial _SweetAlert en window.__notif.
//  • Confirmaciones: reemplaza el confirm() nativo. Un <form data-confirmar="mensaje">
//    muestra un diálogo SweetAlert; si se confirma, reenvía el formulario con requestSubmit
//    (que vuelve a disparar el submit, de modo que el loader global actúe normalmente).
//
// Este script se carga ANTES de loader.js: así su handler de submit se registra primero y,
// al hacer preventDefault + stopImmediatePropagation, el loader no se dispara hasta confirmar.
(function () {
    'use strict';

    // ---------- Toasts (mensajes flash del servidor) ----------
    function toast(icon, title) {
        if (!window.Swal || !title) return;
        Swal.fire({
            toast: true,
            position: 'top-end',
            icon: icon,
            title: title,
            showConfirmButton: false,
            timer: icon === 'error' ? 7000 : 4500,
            timerProgressBar: true,
            didOpen: function (el) {
                el.addEventListener('mouseenter', Swal.stopTimer);
                el.addEventListener('mouseleave', Swal.resumeTimer);
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        var n = window.__notif || {};
        toast('success', n.exito);
        toast('error', n.error);
        toast('warning', n.advertencia);
        toast('info', n.info);
    });

    // ---------- Confirmaciones (reemplazo de confirm()) ----------
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.getAttribute) return;

        var mensaje = form.getAttribute('data-confirmar');
        if (!mensaje || form.dataset.confirmado === '1') return;

        // Sin SweetAlert disponible: dejar el submit normal (no bloquear la acción).
        if (!window.Swal) return;

        e.preventDefault();
        e.stopImmediatePropagation();   // el loader global no debe actuar hasta confirmar

        var peligro = form.getAttribute('data-confirmar-tipo') === 'peligro';
        Swal.fire({
            title: form.getAttribute('data-confirmar-titulo') || '¿Confirmar acción?',
            text: mensaje,
            icon: peligro ? 'warning' : 'question',
            showCancelButton: true,
            confirmButtonText: form.getAttribute('data-confirmar-ok') || (peligro ? 'Sí, continuar' : 'Aceptar'),
            cancelButtonText: 'Cancelar',
            reverseButtons: true,
            focusCancel: peligro,
            confirmButtonColor: peligro ? '#dc3545' : '#2C74B3',
            cancelButtonColor: '#6c757d'
        }).then(function (res) {
            if (res.isConfirmed) {
                form.dataset.confirmado = '1';
                if (typeof form.requestSubmit === 'function') {
                    form.requestSubmit();   // re-dispara submit -> loader global actúa
                } else {
                    form.submit();
                }
            }
        });
    }, false);
})();
