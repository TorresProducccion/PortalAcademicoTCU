using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de moderación de Comentarios (Fase 7). Reutiliza `IComentarioService`. Solo
/// Admin/Coordinador (no Tutor). Autorización resource-based: el alcance del listado y la
/// moderación se acotan por la **compañía de la publicación** del comentario (Admin global;
/// Coordinador por sus compañías), réplica de `ManejadorAccesoCompania` sobre la publicación.
/// El comentar (portal público) sigue en el MVC.
/// </summary>
[ApiController]
[Route("api/comentarios")]
[Authorize(Roles = "Administrador,Coordinador")]
public class ComentariosController : ControllerBase
{
    private readonly IComentarioService _comentarios;
    private readonly IUsuarioActual _usuarioActual;

    public ComentariosController(IComentarioService comentarios, IUsuarioActual usuarioActual)
    {
        _comentarios = comentarios;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ComentarioDto>>> Listar(CancellationToken ct)
    {
        var companiaIds = _usuarioActual.EsAdministrador ? null : _usuarioActual.CompaniaIds;
        var datos = await _comentarios.ListarModeracionAsync(companiaIds, ct);
        return Ok(datos.Select(Map));
    }

    [HttpPost("{id:int}/ocultar")]
    public Task<IActionResult> Ocultar(int id, CancellationToken ct) => Moderar(id, ocultar: true, ct);

    [HttpPost("{id:int}/mostrar")]
    public Task<IActionResult> Mostrar(int id, CancellationToken ct) => Moderar(id, ocultar: false, ct);

    private async Task<IActionResult> Moderar(int id, bool ocultar, CancellationToken ct)
    {
        var comentario = await _comentarios.ObtenerAsync(id, ct);
        if (comentario is null) return NotFound();
        if (!Autorizado(comentario)) return Forbid();

        var error = ocultar
            ? await _comentarios.OcultarAsync(id, ct)
            : await _comentarios.MostrarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    // Réplica de AccesoCompania sobre la publicación del comentario (Admin global; Coordinador por compañía).
    private bool Autorizado(Comentario c)
    {
        if (_usuarioActual.EsAdministrador) return true;
        return c.Publicacion?.CompaniaId is int cid && _usuarioActual.CompaniaIds.Contains(cid);
    }

    private static ComentarioDto Map(Comentario c) => new()
    {
        Id = c.Id,
        UsuarioNombre = c.Usuario?.NombreCompleto,
        PublicacionTitulo = c.Publicacion?.Titulo,
        Contenido = c.Contenido,
        FechaCreacion = c.FechaCreacion,
        Estado = (int)c.Estado
    };
}
