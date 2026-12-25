using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Frontend.ConsumoServices;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Moderación de comentarios. MIGRADO (Fase 7): consume `ProyectoTCU.API` vía
/// `IComentarioApiService` (BFF). El alcance por compañía y la autorización resource-based
/// (vía la publicación del comentario) los aplica la API. La vista NO cambia: se reconstruye
/// la entidad `Comentario` desde el DTO. El comentar (portal público) sigue por Backend.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador,Coordinador")]
public class ComentariosController : Controller
{
    private readonly IComentarioApiService _api;

    public ComentariosController(IComentarioApiService api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var dtos = await _api.ListarAsync();
        // La vista espera IReadOnlyList<Comentario>; reconstruimos lo que consume.
        var modelo = dtos.Select(d => new Comentario
        {
            Id = d.Id,
            Contenido = d.Contenido,
            FechaCreacion = d.FechaCreacion,
            Estado = (EstadoComentario)d.Estado,
            Usuario = d.UsuarioNombre is null ? null : new ApplicationUser { NombreCompleto = d.UsuarioNombre },
            Publicacion = d.PublicacionTitulo is null ? null : new Publicacion { Titulo = d.PublicacionTitulo }
        }).ToList();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ocultar(int id) => await Moderar(_api.OcultarAsync(id), "Comentario oculto.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Mostrar(int id) => await Moderar(_api.MostrarAsync(id), "Comentario visible de nuevo.");

    private async Task<IActionResult> Moderar(Task<ComentarioResultado> accion, string exito)
    {
        var resultado = await accion;
        switch (resultado.Estado)
        {
            case EstadoComentarioApi.NoEncontrado: return NotFound();
            case EstadoComentarioApi.Prohibido: return Forbid();
            case EstadoComentarioApi.Error:
                TempData["Error"] = resultado.Error ?? "No se pudo moderar el comentario.";
                break;
            default:
                TempData["Exito"] = exito;
                break;
        }
        return RedirectToAction(nameof(Index));
    }
}
