using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

public interface IMiCuentaService
{
    Task<IReadOnlyList<Comentario>> MisComentariosAsync(string usuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<Descarga>> MisDescargasAsync(string usuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<string>> MisCompaniasAsync(string usuarioId, CancellationToken ct = default);
}

/// <summary>Actividad personal del usuario autenticado (panel "Mi cuenta").</summary>
public class MiCuentaService : IMiCuentaService
{
    private readonly ApplicationDbContext _db;

    public MiCuentaService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<Comentario>> MisComentariosAsync(string usuarioId, CancellationToken ct = default) =>
        await _db.Comentarios
            .Include(c => c.Publicacion)
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.FechaCreacion)
            .Take(50)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Descarga>> MisDescargasAsync(string usuarioId, CancellationToken ct = default) =>
        await _db.Descargas
            .Include(d => d.Recurso)
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .OrderByDescending(d => d.Fecha)
            .Take(50)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> MisCompaniasAsync(string usuarioId, CancellationToken ct = default) =>
        await _db.UsuarioCompanias
            .Where(uc => uc.UsuarioId == usuarioId)
            .Select(uc => uc.Compania!.Nombre)
            .ToListAsync(ct);
}
