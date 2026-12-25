using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Services;

public interface IPublicacionService
{
    /// <param name="companiaIds">Si no es null, restringe el listado a esas compañías.</param>
    /// <param name="autorId">Si no es null, restringe el listado a ese autor (alcance del Tutor).</param>
    /// <param name="incluirEliminadas">Si es true, incluye las publicaciones en la papelera (solo Admin).</param>
    Task<PagedResult<Publicacion>> ListarAsync(
        string? buscar, EstadoPublicacion? estado, IReadOnlyCollection<int>? companiaIds, string? autorId,
        int page, int pageSize, bool incluirEliminadas = false, CancellationToken ct = default);

    Task<Publicacion?> ObtenerAsync(int id, CancellationToken ct = default);

    Task<int> CrearAsync(PublicacionInput input, CancellationToken ct = default);

    Task<bool> ActualizarAsync(int id, PublicacionInput input, CancellationToken ct = default);

    /// <summary>Borrado LÓGICO: envía la publicación a la papelera (conserva fila y archivos).</summary>
    Task<bool> EliminarAsync(int id, CancellationToken ct = default);

    /// <summary>Restaura una publicación de la papelera (solo Admin).</summary>
    Task<bool> RestaurarAsync(int id, CancellationToken ct = default);

    /// <summary>Eliminación FÍSICA definitiva (solo Admin): borra la fila y sus archivos.</summary>
    Task<bool> EliminarDefinitivoAsync(int id, CancellationToken ct = default);

    Task<int> ContarAsync(CancellationToken ct = default);
}
