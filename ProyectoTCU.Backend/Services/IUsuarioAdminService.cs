using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Services;

public interface IUsuarioAdminService
{
    Task<PagedResult<UsuarioListadoDto>> ListarAsync(string? buscar, int page, int pageSize, CancellationToken ct = default);

    Task<(ApplicationUser? Usuario, string? Rol, List<int> CompaniaIds)> ObtenerAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// Crea el usuario SIN contraseña (estado PendienteActivacion), asigna rol y
    /// compañías, y emite la invitación. Devuelve (usuario, tokenEnClaro) o error.
    /// </summary>
    Task<(ApplicationUser? Usuario, string? Token, string? Error)> CrearAsync(UsuarioAdminInput input, CancellationToken ct = default);

    /// <summary>Actualiza nombre, rol y compañías (el correo no se modifica).</summary>
    Task<string?> ActualizarAsync(string id, UsuarioAdminInput input, CancellationToken ct = default);

    Task<string?> DesactivarAsync(string id, CancellationToken ct = default);

    Task<string?> ReactivarAsync(string id, CancellationToken ct = default);

    /// <summary>Emite una nueva invitación para un usuario pendiente. Devuelve (token, error).</summary>
    Task<(string? Token, string? Error)> ReenviarInvitacionAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// Genera un enlace de recuperación de contraseña para un usuario (Activo/Inactivo, con correo)
    /// reutilizando el token de invitación. Audita quién y cuándo. Devuelve (token, error); el MVC
    /// arma la URL de restablecimiento y envía el correo.
    /// </summary>
    Task<(string? Token, string? Error)> EnviarRecuperacionAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// Auto-registro público: crea una cuenta de rol Lector en estado
    /// PendienteAprobacion (no puede iniciar sesión hasta que el Admin la apruebe).
    /// Devuelve el mensaje de error o null si tuvo éxito.
    /// </summary>
    Task<string?> RegistrarLectorAsync(RegistroInput input, CancellationToken ct = default);

    /// <summary>Aprueba un registro pendiente (→ Activo) y envía el correo de aprobación.</summary>
    Task<string?> AprobarRegistroAsync(string id, CancellationToken ct = default);

    /// <summary>Rechaza un registro pendiente (→ Rechazado).</summary>
    Task<string?> RechazarRegistroAsync(string id, CancellationToken ct = default);
}
