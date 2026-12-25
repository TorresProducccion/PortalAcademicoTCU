using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Niveles académicos (segundo módulo migrado, Fase 2). Reutiliza el
/// servicio de dominio existente (`INivelAcademicoService`); solo expone DTOs.
/// Autorización por JWT (rol Administrador), equivalente al
/// `[Authorize(Roles="Administrador")]` del MVC.
/// </summary>
[ApiController]
[Route("api/niveles")]
[Authorize(Roles = "Administrador")]
public class NivelesController : ControllerBase
{
    private readonly INivelAcademicoService _service;

    public NivelesController(INivelAcademicoService service) => _service = service;

    /// <summary>Grupos con sus niveles (alimenta el listado agrupado y el desplegable del MVC).</summary>
    [HttpGet("grupos")]
    public async Task<ActionResult<IEnumerable<GrupoAcademicoDto>>> ListarGrupos(CancellationToken ct)
    {
        var grupos = await _service.ListarGruposConNivelesAsync(ct);
        return Ok(grupos.Select(MapGrupo));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<NivelAcademicoDto>> Obtener(int id, CancellationToken ct)
    {
        var nivel = await _service.ObtenerAsync(id, ct);
        return nivel is null ? NotFound() : Ok(MapNivel(nivel));
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] NivelAcademicoRequest req, CancellationToken ct)
    {
        var error = await _service.CrearAsync(MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] NivelAcademicoRequest req, CancellationToken ct)
    {
        var error = await _service.ActualizarAsync(id, MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var error = await _service.EliminarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    private static GrupoAcademicoDto MapGrupo(GrupoAcademico g) => new()
    {
        Id = g.Id,
        Nombre = g.Nombre,
        Orden = g.Orden,
        Niveles = g.Niveles.Select(MapNivel).ToList()
    };

    private static NivelAcademicoDto MapNivel(NivelAcademico n) => new()
    {
        Id = n.Id,
        GrupoAcademicoId = n.GrupoAcademicoId,
        GrupoNombre = n.Grupo?.Nombre,
        Nombre = n.Nombre,
        Orden = n.Orden,
        Activo = n.Activo
    };

    private static NivelAcademicoInput MapInput(NivelAcademicoRequest r) => new()
    {
        GrupoAcademicoId = r.GrupoAcademicoId,
        Nombre = r.Nombre,
        Orden = r.Orden,
        Activo = r.Activo
    };
}
