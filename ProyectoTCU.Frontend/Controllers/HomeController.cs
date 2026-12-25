using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Frontend.Helpers;
using ProyectoTCU.Frontend.Models;
using ProyectoTCU.Frontend.Models.ViewModels;
using System.Diagnostics;

namespace ProyectoTCU.Frontend.Controllers
{
    public class HomeController : Controller
    {
        private readonly IPortalPublicoService _portal;
        private readonly ILogger<HomeController> _logger;

        public HomeController(IPortalPublicoService portal, ILogger<HomeController> logger)
        {
            _portal = portal;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new HomeViewModel
            {
                Destacadas = await _portal.ObtenerDestacadasAsync(3),
                Recientes = await _portal.ObtenerRecientesAsync(4),
                Categorias = await _portal.ObtenerCategoriasAsync()
            };
            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Página de error amigable. Clasifica la excepción (API caída / BD caída / general)
        /// para mostrar un mensaje apropiado SIN exponer detalles técnicos. El detalle completo
        /// se registra en el log (Serilog). Usa un layout sin BD (`_LayoutError`).
        /// </summary>
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var excepcion = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
            var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            // Clasificación + contenido amigable centralizados en el helper (sin tecnicismos).
            var tipo = ErroresHelper.ClasificarExcepcion(excepcion);
            var (titulo, mensaje, icono) = ErroresHelper.ContenidoPorTipo(tipo);

            Response.StatusCode = tipo == TipoError.General
                ? StatusCodes.Status500InternalServerError
                : StatusCodes.Status503ServiceUnavailable;

            if (excepcion is not null)
            {
                _logger.LogError(excepcion,
                    "Error no controlado servido al usuario. Tipo={Tipo} RequestId={RequestId} Ruta={Ruta}",
                    tipo, requestId, HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path);
            }

            return View(new ErrorViewModel
            {
                RequestId = requestId,
                Tipo = tipo,
                CodigoHttp = Response.StatusCode,
                Titulo = titulo,
                Mensaje = mensaje,
                Icono = icono
            });
        }
    }
}
