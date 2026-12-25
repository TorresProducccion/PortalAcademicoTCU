using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Compañías (cuarto módulo migrado, Fase 4). Reutiliza el servicio de
/// dominio existente (`ICompaniaService`); solo expone DTOs. Incluye CRUD, borrado lógico
/// y gestión de miembros N:N. Autorización por JWT (rol Administrador), equivalente al
/// `[Authorize(Roles="Administrador")]` del MVC.
/// </summary>
[ApiController]
[Route("api/companias")]
[Authorize(Roles = "Administrador")]
public class CompaniasController : ControllerBase
{
    private readonly ICompaniaService _service;

    public CompaniasController(ICompaniaService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CompaniaDto>>> Listar(CancellationToken ct)
    {
        var datos = await _service.ListarAsync(ct);
        return Ok(datos.Select(Map));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CompaniaDto>> Obtener(int id, CancellationToken ct)
    {
        var compania = await _service.ObtenerAsync(id, ct);
        return compania is null ? NotFound() : Ok(Map(compania));
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CompaniaRequest req, CancellationToken ct)
    {
        var (_, error) = await _service.CrearAsync(MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CompaniaRequest req, CancellationToken ct)
    {
        var error = await _service.ActualizarAsync(id, MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var error = await _service.DesactivarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        var error = await _service.ReactivarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    /// <summary>Composite para la pantalla de miembros: compañía + miembros + usuarios disponibles.</summary>
    [HttpGet("{id:int}/miembros")]
    public async Task<ActionResult<CompaniaMiembrosDto>> Miembros(int id, CancellationToken ct)
    {
        var compania = await _service.ObtenerAsync(id, ct);
        if (compania is null) return NotFound();

        var miembros = await _service.ObtenerMiembrosAsync(id, ct);
        var disponibles = await _service.ObtenerUsuariosDisponiblesAsync(id, ct);

        return Ok(new CompaniaMiembrosDto
        {
            Compania = Map(compania),
            Miembros = miembros.Select(m => new MiembroDto
            {
                UsuarioId = m.UsuarioId,
                NombreCompleto = m.Usuario?.NombreCompleto ?? string.Empty,
                Email = m.Usuario?.Email,
                FechaAsignacion = m.FechaAsignacion
            }).ToList(),
            Disponibles = disponibles.Select(u => new UsuarioDisponibleDto
            {
                Id = u.Id,
                NombreCompleto = u.NombreCompleto,
                Email = u.Email
            }).ToList()
        });
    }

    [HttpPost("{id:int}/miembros")]
    public async Task<IActionResult> AsignarMiembro(int id, [FromBody] string usuarioId, CancellationToken ct)
    {
        var error = await _service.AsignarUsuarioAsync(id, usuarioId, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpDelete("{id:int}/miembros/{usuarioId}")]
    public async Task<IActionResult> QuitarMiembro(int id, string usuarioId, CancellationToken ct)
    {
        var error = await _service.QuitarUsuarioAsync(id, usuarioId, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    private static CompaniaDto Map(Compania c) => new()
    {
        Id = c.Id,
        Nombre = c.Nombre,
        Codigo = c.Codigo,
        Descripcion = c.Descripcion,
        Activa = c.Activa,
        Miembros = c.Usuarios?.Count ?? 0
    };

    private static CompaniaInput MapInput(CompaniaRequest r) => new()
    {
        Nombre = r.Nombre,
        Codigo = r.Codigo,
        Descripcion = r.Descripcion,
        Activa = r.Activa
    };
}
