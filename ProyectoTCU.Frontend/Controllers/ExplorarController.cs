using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Controllers;

/// <summary>
/// Exploración y detalle públicos: solo contenido en estado Publicado.
/// Nota: sin [AllowAnonymous] a nivel de clase porque anularía el [Authorize]
/// de Comentar (las acciones GET ya son públicas por defecto).
/// </summary>
public class ExplorarController : Controller
{
    private const int PageSize = 9;

    private readonly IPortalPublicoService _portal;
    private readonly ICategoriaService _categorias;
    private readonly INivelAcademicoService _niveles;
    private readonly IRecursoService _recursos;
    private readonly IComentarioService _comentarios;
    private readonly UserManager<ApplicationUser> _userManager;

    public ExplorarController(
        IPortalPublicoService portal,
        ICategoriaService categorias,
        INivelAcademicoService niveles,
        IRecursoService recursos,
        IComentarioService comentarios,
        UserManager<ApplicationUser> userManager)
    {
        _portal = portal;
        _categorias = categorias;
        _niveles = niveles;
        _recursos = recursos;
        _comentarios = comentarios;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? categoriaId, int? nivelId, string? buscar, int page = 1)
    {
        var vm = new ExplorarViewModel
        {
            Resultado = await _portal.ExplorarAsync(categoriaId, nivelId, buscar, page, PageSize),
            CategoriaId = categoriaId,
            NivelId = nivelId,
            Buscar = buscar,
            CategoriasDisponibles = (await _categorias.ListarActivasAsync())
                .Select(c => new SelectListItem(c.Nombre, c.Id.ToString())),
            NivelesDisponibles = (await _niveles.ListarActivosAsync())
                .Select(n => new SelectListItem(n.Nombre, n.Id.ToString())
                {
                    Group = new SelectListGroup { Name = n.Grupo?.Nombre ?? "" }
                })
        };
        return View(vm);
    }

    /// <summary>
    /// Devuelve solo la grilla de resultados (partial) para la búsqueda en vivo de Explorar.
    /// Se consume por fetch desde la vista, sin recargar la página.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Buscar(int? categoriaId, int? nivelId, string? buscar, int page = 1)
    {
        var vm = new ExplorarViewModel
        {
            Resultado = await _portal.ExplorarAsync(categoriaId, nivelId, buscar, page, PageSize),
            CategoriaId = categoriaId,
            NivelId = nivelId,
            Buscar = buscar
        };
        return PartialView("_ResultadosExplorar", vm);
    }

    [HttpGet("publicacion/{slug}")]
    public async Task<IActionResult> Detalle(string slug)
    {
        var publicacion = await _portal.ObtenerPorSlugAsync(slug);
        if (publicacion is null) return NotFound();

        var vm = new DetallePublicoViewModel
        {
            Publicacion = publicacion,
            Relacionadas = await _portal.ObtenerRelacionadasAsync(publicacion, 2),
            Recursos = await _recursos.ListarPorPublicacionAsync(publicacion.Id),
            Comentarios = await _comentarios.ListarVisiblesAsync(publicacion.Id)
        };
        return View(vm);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comentar(int publicacionId, string slug, string? contenido)
    {
        var error = await _comentarios.CrearAsync(
            publicacionId, contenido ?? "", _userManager.GetUserId(User)!);

        TempData[error is null ? "Exito" : "Error"] = error ?? "Comentario publicado.";
        return RedirectToAction(nameof(Detalle), new { slug });
    }
}
