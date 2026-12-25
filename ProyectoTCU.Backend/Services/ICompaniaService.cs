using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Services;

public interface ICompaniaService
{
    Task<IReadOnlyList<Compania>> ListarAsync(CancellationToken ct = default);

    /// <summary>Compañías visibles para el usuario actual (todas si es administrador).</summary>
    Task<IReadOnlyList<Compania>> ListarVisiblesAsync(CancellationToken ct = default);

    Task<Compania?> ObtenerAsync(int id, CancellationToken ct = default);

    /// <summary>Crea la compañía. Devuelve (id, null) o (0, mensajeError).</summary>
    Task<(int Id, string? Error)> CrearAsync(CompaniaInput input, CancellationToken ct = default);

    Task<string?> ActualizarAsync(int id, CompaniaInput input, CancellationToken ct = default);

    /// <summary>Borrado lógico: marca la compañía como inactiva. Devuelve mensaje de error o null.</summary>
    Task<string?> DesactivarAsync(int id, CancellationToken ct = default);

    /// <summary>Reactiva una compañía inactiva. Devuelve mensaje de error o null.</summary>
    Task<string?> ReactivarAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioCompania>> ObtenerMiembrosAsync(int companiaId, CancellationToken ct = default);

    Task<IReadOnlyList<ApplicationUser>> ObtenerUsuariosDisponiblesAsync(int companiaId, CancellationToken ct = default);

    Task<string?> AsignarUsuarioAsync(int companiaId, string usuarioId, CancellationToken ct = default);

    Task<string?> QuitarUsuarioAsync(int companiaId, string usuarioId, CancellationToken ct = default);
}
