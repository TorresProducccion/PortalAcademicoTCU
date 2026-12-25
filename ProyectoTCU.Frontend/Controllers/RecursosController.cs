using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;

namespace ProyectoTCU.Frontend.Controllers;

/// <summary>
/// Recursos del portal: listado y descarga. La descarga SIEMPRE pasa por aquí
/// (los archivos viven fuera del webroot) y se registra cada descarga.
/// Plataforma privada: requiere autenticación (vía FallbackPolicy global).
/// </summary>
public class RecursosController : Controller
{
    private readonly IRecursoService _recursos;
    private readonly ICategoriaService _categorias;
    private readonly IAlmacenArchivos _almacen;
    private readonly UserManager<ApplicationUser> _userManager;

    public RecursosController(
        IRecursoService recursos,
        ICategoriaService categorias,
        IAlmacenArchivos almacen,
        UserManager<ApplicationUser> userManager)
    {
        _recursos = recursos;
        _categorias = categorias;
        _almacen = almacen;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? categoriaId)
    {
        ViewData["Categorias"] = await _categorias.ListarActivasAsync();
        ViewData["CategoriaId"] = categoriaId;
        return View(await _recursos.ListarPublicosAsync(categoriaId));
    }

    [HttpGet]
    public async Task<IActionResult> Descargar(int id)
    {
        var recurso = await _recursos.ObtenerAsync(id);
        if (recurso is null || !recurso.Activo) return NotFound();

        // Plataforma privada: la descarga ya exige autenticación (FallbackPolicy global).
        var stream = _almacen.Abrir(recurso.RutaArchivo);
        if (stream is null) return NotFound();

        await _recursos.RegistrarDescargaAsync(
            recurso,
            _userManager.GetUserId(User),
            HttpContext.Connection.RemoteIpAddress?.ToString());

        return File(stream, recurso.TipoMime, recurso.NombreArchivo);
    }
}
