using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Admin de Compañías. MIGRADO (Fase 4): consume `ProyectoTCU.API` vía `ICompaniaApiService`
/// (BFF) en lugar del servicio de dominio directo. Cubre CRUD, borrado lógico y gestión de
/// miembros N:N. Las vistas y ViewModels NO cambian: se mapea el DTO de la API a los tipos
/// (entidades de dominio) que ya usaban.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class CompaniasController : Controller
{
    private readonly ICompaniaApiService _api;

    public CompaniasController(ICompaniaApiService api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.ListarAsync();
        // La vista espera IReadOnlyList<Compania> y usa compania.Usuarios.Count.
        var modelo = dtos.Select(Map).ToList();
        return View(modelo);
    }

    [HttpGet]
    public IActionResult Create() => View(new CompaniaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompaniaFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var error = await _api.CrearAsync(MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Codigo), error);
            return View(vm);
        }

        TempData["Exito"] = "Compañía creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _api.ObtenerAsync(id);
        if (c is null) return NotFound();

        return View(new CompaniaFormViewModel
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Codigo = c.Codigo,
            Descripcion = c.Descripcion,
            Activa = c.Activa
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CompaniaFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var error = await _api.ActualizarAsync(id, MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Codigo), error);
            return View(vm);
        }

        TempData["Exito"] = "Compañía actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var error = await _api.DesactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Compañía desactivada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(int id)
    {
        var error = await _api.ReactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Compañía reactivada.";
        return RedirectToAction(nameof(Index));
    }

    // --- Gestión de miembros (asignación usuario ↔ compañía) ---

    [HttpGet]
    public async Task<IActionResult> Miembros(int id)
    {
        var datos = await _api.ObtenerMiembrosAsync(id);
        if (datos is null) return NotFound();

        var vm = new CompaniaMiembrosViewModel
        {
            Compania = new Compania
            {
                Id = datos.Compania.Id,
                Nombre = datos.Compania.Nombre,
                Codigo = datos.Compania.Codigo,
                Descripcion = datos.Compania.Descripcion,
                Activa = datos.Compania.Activa
            },
            Miembros = datos.Miembros.Select(m => new UsuarioCompania
            {
                UsuarioId = m.UsuarioId,
                FechaAsignacion = m.FechaAsignacion,
                Usuario = new ApplicationUser { Id = m.UsuarioId, NombreCompleto = m.NombreCompleto, Email = m.Email }
            }).ToList(),
            UsuariosDisponibles = datos.Disponibles
                .Select(u => new SelectListItem($"{u.NombreCompleto} ({u.Email})", u.Id))
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsignarUsuario(int id, string? usuarioIdSeleccionado)
    {
        if (string.IsNullOrWhiteSpace(usuarioIdSeleccionado))
        {
            TempData["Error"] = "Selecciona un usuario para asignar.";
            return RedirectToAction(nameof(Miembros), new { id });
        }

        var error = await _api.AsignarUsuarioAsync(id, usuarioIdSeleccionado);
        TempData[error is null ? "Exito" : "Error"] =
            error ?? "Usuario asignado. El cambio aplica en su próximo inicio de sesión.";

        return RedirectToAction(nameof(Miembros), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarUsuario(int id, string usuarioId)
    {
        var error = await _api.QuitarUsuarioAsync(id, usuarioId);
        TempData[error is null ? "Exito" : "Error"] =
            error ?? "Usuario quitado de la compañía. El cambio aplica en su próximo inicio de sesión.";

        return RedirectToAction(nameof(Miembros), new { id });
    }

    private static CompaniaRequest MapearRequest(CompaniaFormViewModel vm) => new()
    {
        Nombre = vm.Nombre,
        Codigo = vm.Codigo,
        Descripcion = vm.Descripcion,
        Activa = vm.Activa
    };

    // La vista de Index espera entidades de dominio; reconstruimos Compania con una
    // colección Usuarios del tamaño correcto para que `Usuarios.Count` funcione.
    private static Compania Map(CompaniaDto d) => new()
    {
        Id = d.Id,
        Nombre = d.Nombre,
        Codigo = d.Codigo,
        Descripcion = d.Descripcion,
        Activa = d.Activa,
        Usuarios = Enumerable.Range(0, d.Miembros).Select(_ => new UsuarioCompania()).ToList()
    };
}
