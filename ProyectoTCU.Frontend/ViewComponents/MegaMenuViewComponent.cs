using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;

namespace ProyectoTCU.Frontend.ViewComponents;

/// <summary>
/// Mega-menú del portal: dos taxonomías públicas — Niveles académicos (agrupados por su
/// Grupo: Primaria/Secundaria/Universidad/Idiomas) y Categorías. Alimenta los desplegables
/// del navbar público. Es de solo lectura y reutiliza los servicios de dominio ya
/// registrados (`INivelAcademicoService`, `ICategoriaService`); mantiene la lógica fuera
/// del layout. Los enlaces llevan a Explorar con el filtro correspondiente.
/// </summary>
public class MegaMenuViewComponent : ViewComponent
{
    private readonly INivelAcademicoService _niveles;
    private readonly ICategoriaService _categorias;

    public MegaMenuViewComponent(INivelAcademicoService niveles, ICategoriaService categorias)
    {
        _niveles = niveles;
        _categorias = categorias;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var grupos = await _niveles.ListarGruposConNivelesAsync();

        // Solo grupos con al menos un nivel ACTIVO; dentro, solo niveles activos (ordenados).
        var gruposVisibles = grupos
            .Select(g => new GrupoMenu(
                g.Nombre,
                g.Niveles.Where(n => n.Activo).OrderBy(n => n.Orden).ToList()))
            .Where(g => g.Niveles.Count > 0)
            .ToList();

        var categorias = await _categorias.ListarActivasAsync();

        return View(new MegaMenuViewModel(gruposVisibles, categorias));
    }
}

/// <summary>Un grupo académico con sus niveles activos (para el mega-menú).</summary>
public record GrupoMenu(string Nombre, IReadOnlyList<NivelAcademico> Niveles);

/// <summary>Datos del mega-menú: grupos (con niveles) + categorías activas.</summary>
public record MegaMenuViewModel(IReadOnlyList<GrupoMenu> Grupos, IReadOnlyList<Categoria> Categorias);
