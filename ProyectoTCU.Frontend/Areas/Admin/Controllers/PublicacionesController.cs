using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.Authorization;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Gestión de Publicaciones. MIGRADO (Fase 6 + Fase 8): TODO el módulo consume
/// `ProyectoTCU.API` (BFF). El CRUD via `IPublicacionApiService`; Details (publicación +
/// historial), EnviarAprobacion (flujo editorial) también via la API (Fase 8). La API maneja
/// archivos (portada/PDF en carpeta compartida), autorización resource-based, alcance por rol
/// y slug. El MVC conserva la validación de archivos y los desplegables. Vistas/ViewModels
/// sin cambios.
/// </summary>
[Area("Admin")]
[Authorize(Policy = PoliticasAcceso.PanelGestion)]
public class PublicacionesController : Controller
{
    private readonly IPublicacionApiService _api;
    private readonly ICompaniaService _companias;
    private readonly ICategoriaService _categorias;
    private readonly INivelAcademicoService _niveles;
    private readonly IUsuarioActual _usuarioActual;

    public PublicacionesController(
        IPublicacionApiService api,
        ICompaniaService companias,
        ICategoriaService categorias,
        INivelAcademicoService niveles,
        IUsuarioActual usuarioActual)
    {
        _api = api;
        _companias = companias;
        _categorias = categorias;
        _niveles = niveles;
        _usuarioActual = usuarioActual;
    }

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.ListarAsync();
        var items = dtos.Select(Map).ToList();
        var vm = new PublicacionIndexViewModel
        {
            Resultado = new PagedResult<Publicacion>
            {
                Items = items,
                Total = items.Count,
                Page = 1,
                PageSize = items.Count == 0 ? 1 : items.Count
            }
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var (dto, estado) = await _api.ObtenerAsync(id);
        if (estado == EstadoPublicacionApi.NoEncontrado) return NotFound();
        if (estado == EstadoPublicacionApi.Prohibido) return Forbid();

        var historial = await _api.ObtenerHistorialAsync(id);
        var vm = new PublicacionDetalleViewModel
        {
            Publicacion = Map(dto!),
            Historial = historial.Select(MapRevision).ToList(),
            PuedeEnviar = dto!.Estado is (int)EstadoPublicacion.Borrador or (int)EstadoPublicacion.Rechazado,
            PuedeRevisar = dto.Estado == (int)EstadoPublicacion.Pendiente &&
                           (User.IsInRole("Administrador") || User.IsInRole("Coordinador"))
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarAprobacion(int id)
    {
        var resultado = await _api.EnviarAprobacionAsync(id);
        switch (resultado.Estado)
        {
            case EstadoPublicacionApi.NoEncontrado: return NotFound();
            case EstadoPublicacionApi.Prohibido: return Forbid();
            case EstadoPublicacionApi.Error: TempData["Error"] = resultado.Error ?? "No se pudo enviar a aprobación."; break;
            default: TempData["Exito"] = "Publicación enviada a aprobación."; break;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new PublicacionFormViewModel
        {
            Estado = EstadoPublicacion.Borrador,
            PuedeElegirEstado = _usuarioActual.EsAdministrador
        };
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Create(PublicacionFormViewModel vm)
    {
        if (!_usuarioActual.EsAdministrador) vm.Estado = EstadoPublicacion.Borrador;
        vm.PuedeElegirEstado = _usuarioActual.EsAdministrador;

        ValidarArchivos(vm);
        if (!ModelState.IsValid)
        {
            await CargarListasAsync(vm);
            return View(vm);
        }

        var error = await _api.CrearAsync(MapearRequest(vm), vm.Portada, vm.Pdf);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(vm.CompaniaId), error);
            await CargarListasAsync(vm);
            return View(vm);
        }

        TempData["Exito"] = "Publicación creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (dto, estado) = await _api.ObtenerAsync(id);
        if (estado == EstadoPublicacionApi.NoEncontrado) return NotFound();
        if (estado == EstadoPublicacionApi.Prohibido) return Forbid();

        var vm = new PublicacionFormViewModel
        {
            Id = dto!.Id,
            Titulo = dto.Titulo,
            Resumen = dto.Resumen,
            Contenido = dto.Contenido,
            CategoriaId = dto.CategoriaId,
            NivelAcademicoId = dto.NivelAcademicoId,
            Estado = (EstadoPublicacion)dto.Estado,
            Destacada = dto.Destacada,
            CompaniaId = dto.CompaniaId,
            CompaniaNombre = dto.CompaniaNombre,
            PuedeElegirEstado = _usuarioActual.EsAdministrador,
            TienePortada = dto.TienePortada,
            PdfNombreActual = dto.PdfNombreOriginal
        };
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, PublicacionFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        if (!_usuarioActual.EsAdministrador) vm.Estado = EstadoPublicacion.Borrador;
        vm.PuedeElegirEstado = _usuarioActual.EsAdministrador;

        ValidarArchivos(vm);
        if (!ModelState.IsValid)
        {
            await RellenarSoloLecturaAsync(vm);
            await CargarListasAsync(vm);
            return View(vm);
        }

        var resultado = await _api.ActualizarAsync(id, MapearRequest(vm), vm.Portada, vm.Pdf);
        switch (resultado.Estado)
        {
            case EstadoPublicacionApi.NoEncontrado:
                return NotFound();
            case EstadoPublicacionApi.Prohibido:
                return Forbid();
            case EstadoPublicacionApi.Error:
                ModelState.AddModelError(string.Empty, resultado.Error ?? "No se pudo actualizar la publicación.");
                await RellenarSoloLecturaAsync(vm);
                await CargarListasAsync(vm);
                return View(vm);
        }

        TempData["Exito"] = "Publicación actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var (dto, estado) = await _api.ObtenerAsync(id);
        if (estado == EstadoPublicacionApi.NoEncontrado) return NotFound();
        if (estado == EstadoPublicacionApi.Prohibido) return Forbid();
        return View(Map(dto!));
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var resultado = await _api.EliminarAsync(id);
        switch (resultado.Estado)
        {
            case EstadoPublicacionApi.NoEncontrado: return NotFound();
            case EstadoPublicacionApi.Prohibido: return Forbid();
            case EstadoPublicacionApi.Error:
                TempData["Error"] = resultado.Error ?? "No se pudo eliminar la publicación.";
                break;
            default:
                // Borrado lógico: desaparece del panel del Tutor/Coordinador (y del muro).
                TempData["Exito"] = "Publicación enviada a la papelera.";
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
            case EstadoPublicacionApi.NoEncontrado: return NotFound();
            case EstadoPublicacionApi.Prohibido: return Forbid();
            case EstadoPublicacionApi.Error:
                TempData["Error"] = resultado.Error ?? "No se pudo restaurar la publicación.";
                break;
            default:
                TempData["Exito"] = "Publicación restaurada. Vuelve a estar disponible para su autor.";
                break;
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
            case EstadoPublicacionApi.NoEncontrado: return NotFound();
            case EstadoPublicacionApi.Prohibido: return Forbid();
            case EstadoPublicacionApi.Error:
                TempData["Error"] = resultado.Error ?? "No se pudo eliminar definitivamente la publicación.";
                break;
            default:
                TempData["Exito"] = "Publicación eliminada definitivamente.";
                break;
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Repuebla campos de solo lectura (compañía + archivo actual) al re-renderizar por error.</summary>
    private async Task RellenarSoloLecturaAsync(PublicacionFormViewModel vm)
    {
        var (dto, _) = await _api.ObtenerAsync(vm.Id);
        if (dto is null) return;
        vm.CompaniaNombre = dto.CompaniaNombre;
        vm.TienePortada = dto.TienePortada;
        vm.PdfNombreActual = dto.PdfNombreOriginal;
    }

    private static readonly string[] ImagenExtensiones = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    /// <summary>Valida tipo y tamaño de portada/PDF; el PDF también por su firma binaria.</summary>
    private void ValidarArchivos(PublicacionFormViewModel vm)
    {
        if (vm.Portada is not null)
        {
            var ext = Path.GetExtension(vm.Portada.FileName).ToLowerInvariant();
            if (!ImagenExtensiones.Contains(ext))
                ModelState.AddModelError(nameof(vm.Portada), "La portada debe ser una imagen (jpg, png, webp o gif).");
            else if (vm.Portada.Length <= 0 || vm.Portada.Length > 4 * 1024 * 1024)
                ModelState.AddModelError(nameof(vm.Portada), "La imagen debe pesar entre 1 byte y 4 MB.");
            else if (!EsImagenValida(vm.Portada))
                ModelState.AddModelError(nameof(vm.Portada), "El archivo no es una imagen válida.");
        }

        if (vm.Pdf is not null)
        {
            var ext = Path.GetExtension(vm.Pdf.FileName).ToLowerInvariant();
            if (ext != ".pdf")
                ModelState.AddModelError(nameof(vm.Pdf), "El archivo adjunto debe ser un PDF.");
            else if (vm.Pdf.Length <= 0 || vm.Pdf.Length > 10 * 1024 * 1024)
                ModelState.AddModelError(nameof(vm.Pdf), "El PDF debe pesar entre 1 byte y 10 MB.");
            else if (!EsPdfValido(vm.Pdf))
                ModelState.AddModelError(nameof(vm.Pdf), "El archivo no es un PDF válido.");
        }
    }

    private static bool EsPdfValido(IFormFile archivo)
    {
        using var s = archivo.OpenReadStream();
        Span<byte> firma = stackalloc byte[5];
        return s.Read(firma) == 5
            && firma[0] == 0x25 && firma[1] == 0x50 && firma[2] == 0x44 && firma[3] == 0x46 && firma[4] == 0x2D;
    }

    /// <summary>Valida la firma binaria de la imagen (JPEG/PNG/GIF/WEBP), no solo la extensión.</summary>
    private static bool EsImagenValida(IFormFile archivo)
    {
        using var s = archivo.OpenReadStream();
        Span<byte> b = stackalloc byte[12];
        var n = s.Read(b);
        if (n < 3) return false;

        // JPEG: FF D8 FF
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true;
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (n >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
            && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A) return true;
        // GIF: "GIF8"
        if (n >= 4 && b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38) return true;
        // WEBP: "RIFF"...."WEBP"
        if (n >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
            && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return true;

        return false;
    }

    private static PublicacionRequest MapearRequest(PublicacionFormViewModel vm) => new()
    {
        Titulo = vm.Titulo,
        Resumen = vm.Resumen,
        Contenido = vm.Contenido,
        CategoriaId = vm.CategoriaId,
        NivelAcademicoId = vm.NivelAcademicoId,
        Estado = (int)vm.Estado,
        Destacada = vm.Destacada,
        CompaniaId = vm.CompaniaId,
        QuitarPortada = vm.QuitarPortada,
        QuitarPdf = vm.QuitarPdf
    };

    // La vista (Index/Delete/Details) espera entidades de dominio; reconstruimos lo que consumen.
    private static Publicacion Map(PublicacionDto d) => new()
    {
        Id = d.Id,
        Titulo = d.Titulo,
        Resumen = d.Resumen,
        Contenido = d.Contenido,
        Destacada = d.Destacada,
        Estado = (EstadoPublicacion)d.Estado,
        FechaCreacion = d.FechaCreacion,
        Eliminada = d.Eliminada,
        FechaEliminacion = d.FechaEliminacion,
        EliminadaPor = d.EliminadaPorNombre is null ? null : new ApplicationUser { NombreCompleto = d.EliminadaPorNombre },
        CompaniaId = d.CompaniaId,
        Compania = d.CompaniaNombre is null ? null : new Compania { Nombre = d.CompaniaNombre },
        Categoria = d.CategoriaId is null ? null : new Categoria { Nombre = d.CategoriaNombre ?? "", Color = d.CategoriaColor ?? "azul" },
        Nivel = d.NivelAcademicoId is null ? null : new NivelAcademico { Nombre = d.NivelNombre ?? "" },
        Autor = d.AutorNombre is null ? null : new ApplicationUser { NombreCompleto = d.AutorNombre },
        // Sentinela de presencia para el detalle (la vista comprueba "is not null" y sirve por /contenido).
        PortadaArchivo = d.TienePortada ? "x" : null,
        PdfArchivo = d.PdfNombreOriginal is null ? null : "x",
        PdfNombreOriginal = d.PdfNombreOriginal
    };

    private static RevisionPublicacion MapRevision(RevisionDto r) => new()
    {
        Accion = (AccionRevision)r.Accion,
        EstadoAnterior = (EstadoPublicacion)r.EstadoAnterior,
        EstadoNuevo = (EstadoPublicacion)r.EstadoNuevo,
        Motivo = r.Motivo,
        Fecha = r.Fecha,
        Revisor = r.RevisorNombre is null ? null : new ApplicationUser { NombreCompleto = r.RevisorNombre }
    };

    private async Task CargarListasAsync(PublicacionFormViewModel vm)
    {
        vm.CategoriasDisponibles = (await _categorias.ListarActivasAsync())
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()));

        vm.NivelesDisponibles = (await _niveles.ListarActivosAsync())
            .Select(n => new SelectListItem(n.Nombre, n.Id.ToString())
            {
                Group = new SelectListGroup { Name = n.Grupo?.Nombre ?? "" }
            });

        var companias = await _companias.ListarVisiblesAsync();
        vm.CompaniasDisponibles = companias
            .Where(c => c.Activa)
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()));
    }
}
