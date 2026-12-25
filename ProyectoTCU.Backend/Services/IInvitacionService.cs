using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Services;

public interface IInvitacionService
{
    /// <summary>
    /// Emite una invitación nueva para el usuario (revoca las pendientes anteriores)
    /// y devuelve el token EN CLARO para construir el enlace. Expira a los 15 días.
    /// </summary>
    Task<string> EmitirAsync(ApplicationUser usuario, CancellationToken ct = default);

    /// <summary>Valida un token. Devuelve el usuario si es válido, o un mensaje de error.</summary>
    Task<(ApplicationUser? Usuario, string? Error)> ValidarTokenAsync(string token, CancellationToken ct = default);

    /// <summary>Marca la invitación del token como usada.</summary>
    Task MarcarUsadaAsync(string token, CancellationToken ct = default);

    /// <summary>Envía (o registra, en desarrollo) el correo de invitación con el enlace de activación.</summary>
    Task EnviarCorreoInvitacionAsync(ApplicationUser usuario, string urlActivacion, CancellationToken ct = default);

    /// <summary>Envía el correo de recuperación de contraseña con el enlace de restablecimiento.</summary>
    Task EnviarCorreoRecuperacionAsync(ApplicationUser usuario, string urlReset, CancellationToken ct = default);
}
