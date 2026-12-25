using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Identity;

/// <summary>
/// Regla de negocio: la nueva contraseña no puede coincidir con ninguna de las
/// últimas 3 utilizadas. Se ejecuta automáticamente en cada cambio o
/// establecimiento de contraseña de Identity.
/// </summary>
public class ValidadorHistorialContrasena : IPasswordValidator<ApplicationUser>
{
    public const int ContrasenasAVerificar = 3;

    private readonly ApplicationDbContext _db;

    public ValidadorHistorialContrasena(ApplicationDbContext db) => _db = db;

    public async Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(user.Id))
        {
            return IdentityResult.Success;
        }

        var ultimosHashes = await _db.HistorialContrasenas
            .AsNoTracking()
            .Where(h => h.UsuarioId == user.Id)
            .OrderByDescending(h => h.FechaCambio)
            .Take(ContrasenasAVerificar)
            .Select(h => h.PasswordHash)
            .ToListAsync();

        foreach (var hash in ultimosHashes)
        {
            var resultado = manager.PasswordHasher.VerifyHashedPassword(user, hash, password);
            if (resultado is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "ContrasenaReutilizada",
                    Description = $"La nueva contraseña no puede ser igual a ninguna de las últimas {ContrasenasAVerificar} utilizadas."
                });
            }
        }

        return IdentityResult.Success;
    }
}
