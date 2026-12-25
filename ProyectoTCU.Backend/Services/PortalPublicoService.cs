using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Services;

/// <summary>Categoría con su número de publicaciones publicadas (para el portal).</summary>
public record CategoriaConConteo(Categoria Categoria, int Publicadas);

public interface IPortalPublicoService
{
    Task<IReadOnlyList<Publicacion>> ObtenerDestacadasAsync(int cantidad, CancellationToken ct = default);

    Task<IReadOnlyList<Publicacion>> ObtenerRecientesAsync(int cantidad, CancellationToken ct = default);

    Task<IReadOnlyList<CategoriaConConteo>> ObtenerCategoriasAsync(CancellationToken ct = default);

    Task<PagedResult<Publicacion>> ExplorarAsync(
        int? categoriaId, int? nivelId, string? buscar, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Detalle por slug. Solo publicaciones en estado Publicado; incrementa el contador de lecturas.</summary>
    Task<Publicacion?> ObtenerPorSlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Publicadas de la misma categoría (excluyendo la actual).</summary>
    Task<IReadOnlyList<Publicacion>> ObtenerRelacionadasAsync(Publicacion publicacion, int cantidad, CancellationToken ct = default);
}

/// <summary>
/// Consultas del portal público. Regla central: SOLO contenido en estado Publicado.
/// Usa el DbContext directamente (consultas de solo lectura).
/// </summary>
public class PortalPublicoService : IPortalPublicoService
{
    private readonly ApplicationDbContext _db;

    public PortalPublicoService(ApplicationDbContext db) => _db = db;

    private IQueryable<Publicacion> Publicadas() =>
        _db.Publicaciones
            .Include(p => p.Autor)
            .Include(p => p.Categoria)
            .Include(p => p.Nivel)
            .Include(p => p.Compania)
            .AsNoTracking()
            .Where(p => p.Estado == EstadoPublicacion.Publicado)
            // No mostrar publicaciones cuya categoría fue desactivada (borrado lógico).
            // Las que no tienen categoría asignada (CategoriaId null) siguen visibles.
            .Where(p => p.Categoria == null || p.Categoria.Activa)
            // Espejo de la regla anterior para el nivel académico: si el nivel está
            // inactivo, sus publicaciones no se muestran en el portal. Las que no tienen
            // nivel asignado (NivelAcademicoId null) siguen visibles.
            .Where(p => p.Nivel == null || p.Nivel.Activo);

    public async Task<IReadOnlyList<Publicacion>> ObtenerDestacadasAsync(int cantidad, CancellationToken ct = default) =>
        await Publicadas()
            .Where(p => p.Destacada)
            .OrderByDescending(p => p.FechaPublicacion)
            .Take(cantidad)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Publicacion>> ObtenerRecientesAsync(int cantidad, CancellationToken ct = default) =>
        await Publicadas()
            .OrderByDescending(p => p.FechaPublicacion)
            .Take(cantidad)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CategoriaConConteo>> ObtenerCategoriasAsync(CancellationToken ct = default)
    {
        var datos = await _db.Categorias
            .AsNoTracking()
            .Where(c => c.Activa)
            .OrderBy(c => c.Nombre)
            .Select(c => new
            {
                Categoria = c,
                Publicadas = _db.Publicaciones.Count(p => p.CategoriaId == c.Id
                    && p.Estado == EstadoPublicacion.Publicado
                    && (p.Nivel == null || p.Nivel.Activo))
            })
            .ToListAsync(ct);

        return datos.Select(d => new CategoriaConConteo(d.Categoria, d.Publicadas)).ToList();
    }

    public async Task<PagedResult<Publicacion>> ExplorarAsync(
        int? categoriaId, int? nivelId, string? buscar, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 9;

        var query = Publicadas();

        if (categoriaId.HasValue) query = query.Where(p => p.CategoriaId == categoriaId.Value);
        if (nivelId.HasValue) query = query.Where(p => p.NivelAcademicoId == nivelId.Value);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var term = buscar.Trim();
            query = query.Where(p =>
                p.Titulo.Contains(term) ||
                (p.Resumen != null && p.Resumen.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(p => p.FechaPublicacion)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Publicacion> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<Publicacion?> ObtenerPorSlugAsync(string slug, CancellationToken ct = default)
    {
        var publicacion = await _db.Publicaciones
            .Include(p => p.Autor)
            .Include(p => p.Categoria)
            .Include(p => p.Nivel)
            .Include(p => p.Compania)
            .FirstOrDefaultAsync(p => p.Slug == slug
                && p.Estado == EstadoPublicacion.Publicado
                // El detalle también se oculta si la categoría o el nivel están desactivados (regla del portal).
                && (p.Categoria == null || p.Categoria.Activa)
                && (p.Nivel == null || p.Nivel.Activo), ct);

        if (publicacion is not null)
        {
            publicacion.Lecturas++;
            await _db.SaveChangesAsync(ct);
        }

        return publicacion;
    }

    public async Task<IReadOnlyList<Publicacion>> ObtenerRelacionadasAsync(
        Publicacion publicacion, int cantidad, CancellationToken ct = default) =>
        await Publicadas()
            .Where(p => p.Id != publicacion.Id && p.CategoriaId == publicacion.CategoriaId)
            .OrderByDescending(p => p.FechaPublicacion)
            .Take(cantidad)
            .ToListAsync(ct);
}
