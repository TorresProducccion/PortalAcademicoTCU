using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.Authorization;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Gestión de recursos. MIGRADO (Fase 5): consume `ProyectoTCU.API` vía `IRecursoApiService`
/// (BFF). La API maneja metadatos + archivo (carpeta `App_Data/recursos` compartida) y la
/// autorización resource-based (Admin / Tutor por propiedad / Coordinador por compañía). El
/// MVC sigue armando los desplegables y validando server-side la asociación a publicación.
/// Las vistas y ViewModels NO cambian.
/// </summary>
[Area("Admin")]
[Authorize(Policy = PoliticasAcceso.PanelGestion)]
public class RecursosController : Controller
{
    private readonly IRecursoApiService _api;
    private readonly ICompaniaService _companias;
    private readonly ICategoriaService _categorias;
    private readonly INivelAcademicoService _niveles;
    private readonly IPublicacionService _publicaciones;
    private readonly IUsuarioActual _usuarioActual;

    public RecursosController(
        IRecursoApiService api,
        ICompaniaService companias,
        ICategoriaService categorias,
        INivelAcademicoService niveles,
        IPublicacionService publicaciones,
        IUsuarioActual usuarioActual)
    {
        _api = api;
        _companias = companias;
        _categorias = categorias;
        _niveles = niveles;
        _publicaciones = publicaciones;
        _usuarioActual = usuarioActual;
    }

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.ListarAsync();
        // La vista espera IReadOnlyList<Recurso>; reconstruimos lo que consume (Nombre,
        // NombreArchivo, Tamaño, Compania.Nombre, Publicacion.Titulo).
        var modelo = dtos.Select(d => new Recurso
        {
            Id = d.Id,
            Nombre = d.Nombre,
            NombreArchivo = d.NombreArchivo,
            TamanoBytes = d.TamanoBytes,
            Activo = !d.Eliminado,
            FechaEliminacion = d.FechaEliminacion,
            EliminadoPor = d.EliminadoPorNombre is null ? null : new ApplicationUser { NombreCompleto = d.EliminadoPorNombre },
            Compania = d.CompaniaNombre is null ? null : new Compania { Nombre = d.CompaniaNombre },
            Publicacion = d.PublicacionTitulo is null ? null : new Publicacion { Titulo = d.PublicacionTitulo }
        }).ToList();
        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new RecursoFormViewModel();
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Create(RecursoFormViewModel vm)
    {
        if (vm.Archivo is null)
        {
            ModelState.AddModelError(nameof(vm.Archivo), "Selecciona el archivo PDF.");
        }

        // La asociación a publicación se valida server-side (no se confía en la UI).
        if (vm.PublicacionId is int pubId && !await PublicacionAsociableAsync(pubId))
        {
            ModelState.AddModelError(nameof(vm.PublicacionId),
                "Solo puedes asociar el recurso a tus publicaciones de tu compañía actual.");
        }

        if (!ModelState.IsValid)
        {
            await CargarListasAsync(vm);
            return View(vm);
        }

        // La autorización por compañía (no subir a compañías ajenas) y la validación del PDF
        // las aplica la API.
        var error = await _api.CrearAsync(MapearRequest(vm), vm.Archivo!);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.Archivo), error);
            await CargarListasAsync(vm);
            return View(vm);
        }

        TempData["Exito"] = "Recurso subido correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (dto, estado) = await _api.ObtenerAsync(id);
        if (estado == EstadoRecurso.NoEncontrado) return NotFound();
        if (estado == EstadoRecurso.Prohibido) return Forbid();

        var vm = new RecursoFormViewModel
        {
            Id = dto!.Id,
            Nombre = dto.Nombre,
            CompaniaId = dto.CompaniaId,
            CompaniaNombre = dto.CompaniaNombre,
            CategoriaId = dto.CategoriaId,
            NivelAcademicoId = dto.NivelAcademicoId,
            PublicacionId = dto.PublicacionId,
            NombreArchivoActual = dto.NombreArchivo
        };
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, RecursoFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        // La compañía no se valida ni cambia al editar; la asociación sí (server-side).
        if (vm.PublicacionId is int pubId && !await PublicacionAsociableAsync(pubId))
        {
            ModelState.AddModelError(nameof(vm.PublicacionId),
                "Solo puedes asociar el recurso a tus publicaciones de tu compañía actual.");
        }

        if (!ModelState.IsValid)
        {
            await RellenarSoloLecturaAsync(vm);
            await CargarListasAsync(vm);
            return View(vm);
        }

        var resultado = await _api.ActualizarAsync(id, MapearRequest(vm), vm.Archivo);
        switch (resultado.Estado)
        {
            case EstadoRecurso.NoEncontrado:
                return NotFound();
            case EstadoRecurso.Prohibido:
                return Forbid();
            case EstadoRecurso.Error:
                ModelState.AddModelError(nameof(vm.Archivo), resultado.Error ?? "No se pudo actualizar el recurso.");
                await RellenarSoloLecturaAsync(vm);
                await CargarListasAsync(vm);
                return View(vm);
        }

        TempData["Exito"] = "Recurso actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resultado = await _api.EliminarAsync(id);
        switch (resultado.Estado)
        {
            case EstadoRecurso.NoEncontrado:
                return NotFound();
            case EstadoRecurso.Prohibido:
                return Forbid();
            case EstadoRecurso.Error:
                TempData["Error"] = resultado.Error ?? "No se pudo eliminar el recurso.";
                break;
            default:
                // Borrado lógico: desaparece del panel del Tutor/Coordinador.
                TempData["Exito"] = "Recurso enviado a la papelera.";
                break;
        }
        return RedirectToAction(nameof(Index));
    }

    // ===== Papelera (solo Admin): restaurar / eliminar definitivamente =====

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Restaurar(int id)
    {
        var resultado = await _api.RestaurarAsync(id);
        switch (resultado.Estado)
        {
            case EstadoRecurso.NoEncontrado: return NotFound();
            case EstadoRecurso.Prohibido: return Forbid();
            case EstadoRecurso.Error: TempData["Error"] = resultado.Error ?? "No se pudo restaurar el recurso."; break;
            default: TempData["Exito"] = "Recurso restaurado. Vuelve a estar disponible."; break;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> EliminarDefinitivo(int id)
    {
        var resultado = await _api.EliminarDefinitivoAsync(id);
        switch (resultado.Estado)
        {
            case EstadoRecurso.NoEncontrado: return NotFound();
            case EstadoRecurso.Prohibido: return Forbid();
            case EstadoRecurso.Error: TempData["Error"] = resultado.Error ?? "No se pudo eliminar definitivamente el recurso."; break;
            default: TempData["Exito"] = "Recurso eliminado definitivamente."; break;
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Repuebla los campos de solo lectura (archivo actual + compañía) al re-renderizar por error.</summary>
    private async Task RellenarSoloLecturaAsync(RecursoFormViewModel vm)
    {
        var (dto, _) = await _api.ObtenerAsync(vm.Id);
        vm.NombreArchivoActual = dto?.NombreArchivo;
        vm.CompaniaNombre = dto?.CompaniaNombre;
    }

    /// <summary>
    /// Indica si el usuario puede ASOCIAR un recurso a esa publicación: Admin → cualquiera;
    /// Coordinador → de su compañía actual; Tutor → propia Y de su compañía actual.
    /// </summary>
    private async Task<bool> PublicacionAsociableAsync(int publicacionId)
    {
        if (_usuarioActual.EsAdministrador) return true;

        var pub = await _publicaciones.ObtenerAsync(publicacionId);
        if (pub is null) return false;

        if (pub.CompaniaId is null || !_usuarioActual.CompaniaIds.Contains(pub.CompaniaId.Value))
        {
            return false;
        }

        if (_usuarioActual.EsCoordinador) return true;
        return pub.AutorId == _usuarioActual.UsuarioId;
    }

    private static RecursoRequest MapearRequest(RecursoFormViewModel vm) => new()
    {
        Nombre = vm.Nombre,
        CompaniaId = vm.CompaniaId,
        CategoriaId = vm.CategoriaId,
        NivelAcademicoId = vm.NivelAcademicoId,
        PublicacionId = vm.PublicacionId
    };

    private async Task CargarListasAsync(RecursoFormViewModel vm)
    {
        vm.CompaniasDisponibles = (await _companias.ListarVisiblesAsync())
            .Where(c => c.Activa).Select(c => new SelectListItem(c.Nombre, c.Id.ToString()));
        vm.CategoriasDisponibles = (await _categorias.ListarActivasAsync())
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()));
        vm.NivelesDisponibles = (await _niveles.ListarActivosAsync())
            .Select(n => new SelectListItem(n.Nombre, n.Id.ToString()));

        IReadOnlyCollection<int>? companiaFiltro = _usuarioActual.EsAdministrador ? null : _usuarioActual.CompaniaIds;
        string? autorFiltro = (!_usuarioActual.EsAdministrador && !_usuarioActual.EsCoordinador)
            ? _usuarioActual.UsuarioId : null;
        var publicaciones = await _publicaciones.ListarAsync(null, null, companiaFiltro, autorFiltro, 1, 200);
        vm.PublicacionesDisponibles = publicaciones.Items
            .Select(p => new SelectListItem(p.Titulo, p.Id.ToString()));
    }
}
