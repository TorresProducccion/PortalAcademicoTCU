using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Historial de hashes de contraseña por usuario. Soporta la regla de negocio:
/// "la nueva contraseña no puede ser igual a ninguna de las últimas 3".
/// </summary>
public class HistorialContrasena
{
    public int Id { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public DateTime FechaCambio { get; set; } = DateTime.UtcNow;
}
