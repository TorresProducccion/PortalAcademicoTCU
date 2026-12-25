using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de la bandeja de aprobaciones (Fase 8). Reutiliza `IFlujoEditorialService`.
/// Solo Admin/Coordinador. El correo al autor (aprobar/rechazar) lo envía el servicio
/// (best-effort) con la `UrlDetalle` que arma el MVC. Autorización resource-based sobre la
/// publicación (Admin global; Coordinador por la compañía de la publicación).
/// </summary>
[ApiController]
[Route("api/aprobaciones")]
[Authorize(Roles = "Administrador,Coordinador")]
public class AprobacionesController : ControllerBase
{
    private readonly IFlujoEditorialService _flujo;
    private readonly IPublicacionService _publicaciones;
    private readonly IUsuarioActual _usuarioActual;

    public AprobacionesController(
        IFlujoEditorialService flujo,
        IPublicacionService publicaciones,
        IUsuarioActual usuarioActual)
    {
        _flujo = flujo;
        _publicaciones = publicaciones;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PublicacionDto>>> Pendientes(CancellationToken ct)
    {
        var companiaIds = _usuarioActual.EsAdministrador ? null : _usuarioActual.CompaniaIds;
        var datos = await _flujo.ListarPendientesAsync(companiaIds, ct);
        return Ok(datos.Select(MapPublicacion));
    }

    [HttpPost("{id:int}/aprobar")]
    public async Task<IActionResult> Aprobar(int id, [FromBody] ResolucionRequest req, CancellationToken ct)
    {
        if (!await AutorizadoAsync(id, ct)) return Forbid();
        var error = await _flujo.AprobarAsync(id, req.UrlDetalle, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id:int}/rechazar")]
    public async Task<IActionResult> Rechazar(int id, [FromBody] ResolucionRequest req, CancellationToken ct)
    {
        if (!await AutorizadoAsync(id, ct)) return Forbid();
        var error = await _flujo.RechazarAsync(id, req.Motivo ?? string.Empty, req.UrlDetalle, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    // Resource-based sobre la publicación: Admin siempre; Coordinador por la compañía de la publicación.
    private async Task<bool> AutorizadoAsync(int publicacionId, CancellationToken ct)
    {
        if (_usuarioActual.EsAdministrador) return true;
        var pub = await _publicaciones.ObtenerAsync(publicacionId, ct);
        return pub?.CompaniaId is int cid && _usuarioActual.CompaniaIds.Contains(cid);
    }

    private static PublicacionDto MapPublicacion(Publicacion p) => new()
    {
        Id = p.Id,
        Titulo = p.Titulo,
        Estado = (int)p.Estado,
        FechaCreacion = p.FechaCreacion,
        CompaniaId = p.CompaniaId,
        CompaniaNombre = p.Compania?.Nombre,
        NivelAcademicoId = p.NivelAcademicoId,
        NivelNombre = p.Nivel?.Nombre,
        AutorNombre = p.Autor?.NombreCompleto
    };
}
