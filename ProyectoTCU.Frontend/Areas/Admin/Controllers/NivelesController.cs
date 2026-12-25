using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Admin de Niveles académicos. MIGRADO (Fase 2): ahora consume `ProyectoTCU.API` vía
/// `INivelApiService` (BFF) en lugar del servicio de dominio directo. Las vistas y
/// ViewModels NO cambian: se mapea el DTO de la API a los tipos que ya usaban.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class NivelesController : Controller
{
    private readonly INivelApiService _api;

    public NivelesController(INivelApiService api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var grupos = await _api.ListarGruposConNivelesAsync();
        // La vista espera IReadOnlyList<GrupoAcademico>; reconstruimos esas entidades.
        var modelo = grupos.Select(Map).ToList();
        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new NivelFormViewModel();
        await CargarGruposAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NivelFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await CargarGruposAsync(vm);
            return View(vm);
        }

        var error = await _api.CrearAsync(MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Nombre), error);
            await CargarGruposAsync(vm);
            return View(vm);
        }

        TempData["Exito"] = "Nivel creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var nivel = await _api.ObtenerAsync(id);
        if (nivel is null) return NotFound();

        var vm = new NivelFormViewModel
        {
            Id = nivel.Id,
            GrupoAcademicoId = nivel.GrupoAcademicoId,
            Nombre = nivel.Nombre,
            Orden = nivel.Orden,
            Activo = nivel.Activo
        };
        await CargarGruposAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NivelFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await CargarGruposAsync(vm);
            return View(vm);
        }

        var error = await _api.ActualizarAsync(id, MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Nombre), error);
            await CargarGruposAsync(vm);
            return View(vm);
        }

        TempData["Exito"] = "Nivel actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var error = await _api.EliminarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Nivel eliminado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarGruposAsync(NivelFormViewModel vm)
    {
        var grupos = await _api.ListarGruposConNivelesAsync();
        vm.GruposDisponibles = grupos
            .Select(g => new SelectListItem(g.Nombre, g.Id.ToString()))
            .ToList();
    }

    private static NivelAcademicoRequest MapearRequest(NivelFormViewModel vm) => new()
    {
        GrupoAcademicoId = vm.GrupoAcademicoId!.Value,
        Nombre = vm.Nombre,
        Orden = vm.Orden,
        Activo = vm.Activo
    };

    // La vista de Index espera entidades de dominio (GrupoAcademico con sus Niveles);
    // las reconstruimos a partir del DTO para no tocar la vista ni el ViewModel.
    private static GrupoAcademico Map(GrupoAcademicoDto d) => new()
    {
        Id = d.Id,
        Nombre = d.Nombre,
        Orden = d.Orden,
        Niveles = d.Niveles.Select(n => new NivelAcademico
        {
            Id = n.Id,
            GrupoAcademicoId = n.GrupoAcademicoId,
            Nombre = n.Nombre,
            Orden = n.Orden,
            Activo = n.Activo
        }).ToList()
    };
}
