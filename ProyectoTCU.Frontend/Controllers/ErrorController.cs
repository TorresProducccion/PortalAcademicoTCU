using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Frontend.Helpers;
using ProyectoTCU.Frontend.Models;
using System.Diagnostics;

namespace ProyectoTCU.Frontend.Controllers;

/// <summary>
/// Páginas de error amigables por código HTTP (400/401/403/404/429…). La invoca
/// <c>UseStatusCodePagesWithReExecute("/Error/{0}")</c>, que conserva el código de estado
/// original en la respuesta. Usa la vista <c>Error.cshtml</c> (layout <c>_LayoutError</c> sin BD)
/// y el helper de errores para no duplicar mensajes. Nunca expone detalles técnicos.
/// </summary>
[AllowAnonymous]
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger) => _logger = logger;

    [Route("/Error/{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        var (titulo, mensaje, icono) = ErroresHelper.ContenidoPorCodigo(code);

        var original = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        _logger.LogWarning("HTTP {Code} servido al usuario. RequestId={RequestId} Ruta={Ruta}",
            code, requestId, original?.OriginalPath);

        return View("Error", new ErrorViewModel
        {
            RequestId = requestId,
            CodigoHttp = code,
            Titulo = titulo,
            Mensaje = mensaje,
            Icono = icono
        });
    }
}
