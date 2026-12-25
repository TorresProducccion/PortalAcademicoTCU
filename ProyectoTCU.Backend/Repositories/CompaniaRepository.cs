using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Repositories;

public class CompaniaRepository : ICompaniaRepository
{
    private readonly ApplicationDbContext _db;

    public CompaniaRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<Compania>> ListarAsync(CancellationToken ct = default) =>
        await _db.Companias
            .Include(c => c.Usuarios)
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .ToListAsync(ct);

    public Task<Compania?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Companias.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> CodigoExisteAsync(string codigo, int? excludeId = null, CancellationToken ct = default) =>
        _db.Companias.AnyAsync(c => c.Codigo == codigo && (excludeId == null || c.Id != excludeId), ct);

    public async Task<IReadOnlyList<UsuarioCompania>> GetMiembrosAsync(int companiaId, CancellationToken ct = default) =>
        await _db.UsuarioCompanias
            .Include(uc => uc.Usuario)
            .AsNoTracking()
            .Where(uc => uc.CompaniaId == companiaId)
            .OrderBy(uc => uc.Usuario!.NombreCompleto)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ApplicationUser>> GetUsuariosNoAsignadosAsync(int companiaId, CancellationToken ct = default) =>
        await _db.Users
            .AsNoTracking()
            .Where(u => !_db.UsuarioCompanias.Any(uc => uc.CompaniaId == companiaId && uc.UsuarioId == u.Id))
            .OrderBy(u => u.NombreCompleto)
            .ToListAsync(ct);

    public Task<bool> EstaAsignadoAsync(int companiaId, string usuarioId, CancellationToken ct = default) =>
        _db.UsuarioCompanias.AnyAsync(uc => uc.CompaniaId == companiaId && uc.UsuarioId == usuarioId, ct);

    public async Task AddAsync(Compania compania, CancellationToken ct = default) =>
        await _db.Companias.AddAsync(compania, ct);

    public void Update(Compania compania) => _db.Companias.Update(compania);

    public async Task AddMiembroAsync(UsuarioCompania asignacion, CancellationToken ct = default) =>
        await _db.UsuarioCompanias.AddAsync(asignacion, ct);

    public void RemoveMiembro(UsuarioCompania asignacion) => _db.UsuarioCompanias.Remove(asignacion);

    public Task<UsuarioCompania?> GetMiembroAsync(int companiaId, string usuarioId, CancellationToken ct = default) =>
        _db.UsuarioCompanias.FirstOrDefaultAsync(
            uc => uc.CompaniaId == companiaId && uc.UsuarioId == usuarioId, ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
