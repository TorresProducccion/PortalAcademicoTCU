using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Publicacion> Destacadas { get; set; } = Array.Empty<Publicacion>();
    public IReadOnlyList<Publicacion> Recientes { get; set; } = Array.Empty<Publicacion>();
    public IReadOnlyList<CategoriaConConteo> Categorias { get; set; } = Array.Empty<CategoriaConConteo>();
}

public class ExplorarViewModel
{
    public PagedResult<Publicacion> Resultado { get; set; } = new();
    public int? CategoriaId { get; set; }
    public int? NivelId { get; set; }
    public string? Buscar { get; set; }

    public IEnumerable<SelectListItem> CategoriasDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> NivelesDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
}

public class MiCuentaViewModel
{
    public ProyectoTCU.Backend.Models.Identity.ApplicationUser Usuario { get; set; } = null!;
    public string? Rol { get; set; }
    public IReadOnlyList<string> Companias { get; set; } = Array.Empty<string>();
    public IReadOnlyList<Comentario> Comentarios { get; set; } = Array.Empty<Comentario>();
    public IReadOnlyList<Descarga> Descargas { get; set; } = Array.Empty<Descarga>();
}

public class DetallePublicoViewModel
{
    public Publicacion Publicacion { get; set; } = null!;
    public IReadOnlyList<Publicacion> Relacionadas { get; set; } = Array.Empty<Publicacion>();
    public IReadOnlyList<Recurso> Recursos { get; set; } = Array.Empty<Recurso>();
    public IReadOnlyList<Comentario> Comentarios { get; set; } = Array.Empty<Comentario>();
}
