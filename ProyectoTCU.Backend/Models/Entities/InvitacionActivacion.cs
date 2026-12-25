using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Invitación para activar una cuenta creada por el Administrador.
/// Guarda solo el HASH del token (nunca el token en claro) y expira a los 15 días.
/// </summary>
public class InvitacionActivacion
{
    public int Id { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    /// <summary>SHA-256 (hex) del token enviado por correo.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime FechaEmision { get; set; } = DateTime.UtcNow;
    public DateTime FechaExpiracion { get; set; }
    public DateTime? FechaUso { get; set; }

    public EstadoInvitacion Estado { get; set; } = EstadoInvitacion.Pendiente;

    public string? EmitidaPorId { get; set; }
}
