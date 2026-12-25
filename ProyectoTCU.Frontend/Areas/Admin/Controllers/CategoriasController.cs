using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Admin de Categorías. MIGRADO (Fase 1): ahora consume `ProyectoTCU.API` vía
/// `ICategoriaApiService` (BFF) en lugar del servicio de dominio directo. Las vistas
/// y ViewModels NO cambian: se mapea el DTO de la API a los tipos que ya usaban.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class CategoriasController : Controller
{
    private readonly ICategoriaApiService _api;

    public CategoriasController(ICategoriaApiService api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.ListarAsync();
        // La vista espera (Categoria, int Publicaciones); reconstruimos esos tipos.
        var modelo = dtos
            .Select(d => (Map(d), d.Publicaciones))
            .ToList();
        return View(modelo);
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoriaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoriaFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var error = await _api.CrearAsync(MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Nombre), error);
            return View(vm);
        }

        TempData["Exito"] = "Categoría creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var categoria = await _api.ObtenerAsync(id);
        if (categoria is null) return NotFound();

        return View(new CategoriaFormViewModel
        {
            Id = categoria.Id,
            Nombre = categoria.Nombre,
            Icono = categoria.Icono,
            Color = categoria.Color,
            Activa = categoria.Activa
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoriaFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var error = await _api.ActualizarAsync(id, MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Nombre), error);
            return View(vm);
        }

        TempData["Exito"] = "Categoría actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var error = await _api.DesactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Categoría desactivada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(int id)
    {
        var error = await _api.ReactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Categoría reactivada.";
        return RedirectToAction(nameof(Index));
    }

    private static Categoria Map(Contracts.Dtos.CategoriaDto d) => new()
    {
        Id = d.Id,
        Nombre = d.Nombre,
        Icono = d.Icono,
        Color = d.Color,
        Activa = d.Activa
    };

    private static CategoriaRequest MapearRequest(CategoriaFormViewModel vm) => new()
    {
        Nombre = vm.Nombre,
        Icono = vm.Icono,
        Color = vm.Color,
        Activa = vm.Activa
    };
}
