using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

public interface IAuditoriaService
{
    /// <summary>
    /// Registra una acción sensible en la bitácora. El usuario, su nombre y la IP
    /// se obtienen automáticamente de <see cref="IUsuarioActual"/>.
    /// </summary>
    Task RegistrarAsync(string accion, string entidad, string? entidadId, string? detalle,
        CancellationToken ct = default);

    Task<PagedResult<RegistroAuditoria>> ListarAsync(
        string? buscar, int page, int pageSize, CancellationToken ct = default);
}
