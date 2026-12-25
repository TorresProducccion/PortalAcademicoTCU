using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Frontend.ConsumoServices;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Bandeja de aprobaciones del flujo editorial. MIGRADO (Fase 8): consume `ProyectoTCU.API`
/// vía `IAprobacionApiService` (BFF). El alcance por compañía y la autorización resource-based
/// los aplica la API; el correo al autor lo envía el servicio de dominio con la `UrlDetalle`
/// que arma este controlador. La vista NO cambia: se reconstruye `Publicacion` desde el DTO.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador,Coordinador")]
public class AprobacionesController : Controller
{
    private readonly IAprobacionApiService _api;

    public AprobacionesController(IAprobacionApiService api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.PendientesAsync();
        var modelo = dtos.Select(d => new Publicacion
        {
            Id = d.Id,
            Titulo = d.Titulo,
            FechaCreacion = d.FechaCreacion,
            Compania = d.CompaniaNombre is null ? null : new Compania { Nombre = d.CompaniaNombre },
            Nivel = d.NivelAcademicoId is null ? null : new NivelAcademico { Nombre = d.NivelNombre ?? "" },
            Autor = d.AutorNombre is null ? null : new ApplicationUser { NombreCompleto = d.AutorNombre }
        }).ToList();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int id)
    {
        var url = Url.Action("Details", "Publicaciones", new { area = "Admin", id }, Request.Scheme);
        // El resultado del correo (best-effort) queda en la auditoría; no se afirma aquí el envío.
        return Resolver(await _api.AprobarAsync(id, url), "Publicación aprobada. Se intentó notificar al autor por correo.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id, string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Error"] = "Debes indicar el motivo del rechazo.";
            return RedirectToAction(nameof(Index));
        }

        var url = Url.Action("Details", "Publicaciones", new { area = "Admin", id }, Request.Scheme);
        return Resolver(await _api.RechazarAsync(id, motivo, url), "Publicación rechazada. Se intentó notificar al autor por correo.");
    }

    private IActionResult Resolver(AprobacionResultado r, string exito)
    {
        switch (r.Estado)
        {
            case EstadoAprobacionApi.NoEncontrado: return NotFound();
            case EstadoAprobacionApi.Prohibido: return Forbid();
            case EstadoAprobacionApi.Error: TempData["Error"] = r.Error ?? "No se pudo completar la acción."; break;
            default: TempData["Exito"] = exito; break;
        }
        return RedirectToAction(nameof(Index));
    }
}
