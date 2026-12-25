using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Repositories;

public interface IPublicacionRepository
{
    /// <param name="companiaIds">Si no es null, solo devuelve publicaciones de esas compañías.</param>
    /// <param name="autorId">Si no es null, solo devuelve publicaciones de ese autor (alcance del Tutor).</param>
    /// <param name="incluirEliminadas">Si es true, incluye las publicaciones en la papelera (solo Admin).</param>
    Task<(IReadOnlyList<Publicacion> Items, int Total)> GetPagedAsync(
        string? buscar, EstadoPublicacion? estado, IReadOnlyCollection<int>? companiaIds, string? autorId,
        int page, int pageSize, bool incluirEliminadas = false, CancellationToken ct = default);

    /// <param name="incluirEliminadas">Si es true, encuentra también una publicación en la papelera.</param>
    Task<Publicacion?> GetByIdAsync(int id, bool incluirEliminadas = false, CancellationToken ct = default);

    Task<bool> SlugExistsAsync(string slug, int? excludeId = null, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task AddAsync(Publicacion publicacion, CancellationToken ct = default);

    void Update(Publicacion publicacion);

    void Remove(Publicacion publicacion);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
