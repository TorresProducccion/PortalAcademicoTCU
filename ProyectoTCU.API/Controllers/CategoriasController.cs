using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Categorías (primer módulo migrado, Fase 1). Reutiliza el servicio de
/// dominio existente (`ICategoriaService`); solo expone DTOs. Autorización por JWT
/// (rol Administrador), equivalente al `[Authorize(Roles="Administrador")]` del MVC.
/// </summary>
[ApiController]
[Route("api/categorias")]
[Authorize(Roles = "Administrador")]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaService _service;

    public CategoriasController(ICategoriaService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoriaDto>>> Listar(CancellationToken ct)
    {
        var datos = await _service.ListarAsync(ct);
        return Ok(datos.Select(d => Map(d.Categoria, d.Publicaciones)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoriaDto>> Obtener(int id, CancellationToken ct)
    {
        var categoria = await _service.ObtenerAsync(id, ct);
        return categoria is null ? NotFound() : Ok(Map(categoria, 0));
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CategoriaRequest req, CancellationToken ct)
    {
        var error = await _service.CrearAsync(MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CategoriaRequest req, CancellationToken ct)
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

    private static CategoriaDto Map(Categoria c, int publicaciones) => new()
    {
        Id = c.Id,
        Nombre = c.Nombre,
        Icono = c.Icono,
        Color = c.Color,
        Activa = c.Activa,
        Publicaciones = publicaciones
    };

    private static CategoriaInput MapInput(CategoriaRequest r) => new()
    {
        Nombre = r.Nombre,
        Icono = r.Icono,
        Color = r.Color,
        Activa = r.Activa
    };
}
