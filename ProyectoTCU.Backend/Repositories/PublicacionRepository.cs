using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Repositories;

public class PublicacionRepository : IPublicacionRepository
{
    private readonly ApplicationDbContext _db;

    public PublicacionRepository(ApplicationDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Publicacion> Items, int Total)> GetPagedAsync(
        string? buscar, EstadoPublicacion? estado, IReadOnlyCollection<int>? companiaIds, string? autorId,
        int page, int pageSize, bool incluirEliminadas = false, CancellationToken ct = default)
    {
        var query = _db.Publicaciones
            .Include(p => p.Autor)
            .Include(p => p.Compania)
            .Include(p => p.Categoria)
            .Include(p => p.Nivel)
            .Include(p => p.EliminadaPor)
            .AsNoTracking()
            .AsQueryable();

        // El Admin ve la papelera (borrado lógico) PERO NO las de compañías desactivadas:
        // se ignora solo el filtro de borrado lógico, conservando el de compañía activa.
        if (incluirEliminadas) query = query.IgnoreQueryFilters(new[] { ApplicationDbContext.FiltroSoftDelete });

        if (companiaIds is not null)
        {
            query = query.Where(p => p.CompaniaId != null && companiaIds.Contains(p.CompaniaId.Value));
        }

        if (!string.IsNullOrEmpty(autorId))
        {
            query = query.Where(p => p.AutorId == autorId);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var term = buscar.Trim();
            query = query.Where(p =>
                p.Titulo.Contains(term) ||
                (p.Categoria != null && p.Categoria.Nombre.Contains(term)) ||
                (p.Nivel != null && p.Nivel.Nombre.Contains(term)));
        }

        if (estado.HasValue)
        {
            query = query.Where(p => p.Estado == estado.Value);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(p => p.FechaCreacion)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Publicacion?> GetByIdAsync(int id, bool incluirEliminadas = false, CancellationToken ct = default)
    {
        var query = _db.Publicaciones
            .Include(p => p.Autor)
            .Include(p => p.Compania)
            .Include(p => p.Categoria)
            .Include(p => p.Nivel)
            .Include(p => p.EliminadaPor)
            .AsQueryable();

        if (incluirEliminadas) query = query.IgnoreQueryFilters();

        return query.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    // El slug debe ser único incluso frente a publicaciones en la papelera (evita colisiones
    // si luego se restauran), por eso se ignora el filtro global de borrado lógico.
    public Task<bool> SlugExistsAsync(string slug, int? excludeId = null, CancellationToken ct = default) =>
        _db.Publicaciones.IgnoreQueryFilters().AnyAsync(p => p.Slug == slug && (excludeId == null || p.Id != excludeId), ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.Publicaciones.CountAsync(ct);

    public async Task AddAsync(Publicacion publicacion, CancellationToken ct = default) =>
        await _db.Publicaciones.AddAsync(publicacion, ct);

    public void Update(Publicacion publicacion) => _db.Publicaciones.Update(publicacion);

    public void Remove(Publicacion publicacion) => _db.Publicaciones.Remove(publicacion);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
