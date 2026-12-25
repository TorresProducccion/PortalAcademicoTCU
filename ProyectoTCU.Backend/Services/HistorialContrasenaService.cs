using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Services;

public interface IHistorialContrasenaService
{
    /// <summary>Guarda el hash actual del usuario en el historial (llamar tras cada cambio exitoso).</summary>
    Task RegistrarAsync(ApplicationUser usuario, CancellationToken ct = default);
}

public class HistorialContrasenaService : IHistorialContrasenaService
{
    private readonly ApplicationDbContext _db;

    public HistorialContrasenaService(ApplicationDbContext db) => _db = db;

    public async Task RegistrarAsync(ApplicationUser usuario, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(usuario.PasswordHash)) return;

        _db.HistorialContrasenas.Add(new HistorialContrasena
        {
            UsuarioId = usuario.Id,
            PasswordHash = usuario.PasswordHash,
            FechaCambio = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }
}
