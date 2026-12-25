using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Repositories;

public interface ICompaniaRepository
{
    Task<IReadOnlyList<Compania>> ListarAsync(CancellationToken ct = default);

    Task<Compania?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<bool> CodigoExisteAsync(string codigo, int? excludeId = null, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioCompania>> GetMiembrosAsync(int companiaId, CancellationToken ct = default);

    Task<IReadOnlyList<ApplicationUser>> GetUsuariosNoAsignadosAsync(int companiaId, CancellationToken ct = default);

    Task<bool> EstaAsignadoAsync(int companiaId, string usuarioId, CancellationToken ct = default);

    Task AddAsync(Compania compania, CancellationToken ct = default);
    void Update(Compania compania);

    Task AddMiembroAsync(UsuarioCompania asignacion, CancellationToken ct = default);
    void RemoveMiembro(UsuarioCompania asignacion);
    Task<UsuarioCompania?> GetMiembroAsync(int companiaId, string usuarioId, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
