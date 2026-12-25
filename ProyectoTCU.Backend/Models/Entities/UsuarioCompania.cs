using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Asignación usuario ↔ compañía (N:N). Un coordinador o tutor puede
/// pertenecer a varias compañías y una compañía tener varios miembros.
/// </summary>
public class UsuarioCompania
{
    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public int CompaniaId { get; set; }
    public Compania? Compania { get; set; }

    public DateTime FechaAsignacion { get; set; } = DateTime.UtcNow;
}
