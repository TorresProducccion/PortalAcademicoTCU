namespace ProyectoTCU.Contracts.Responses;

/// <summary>
/// Resultado de crear un usuario o reenviar su invitación: el token en claro (para que
/// el MVC arme el enlace de activación) + datos para el correo. La API NO envía el correo
/// de invitación porque el enlace de activación apunta a una ruta del MVC.
/// </summary>
public class InvitacionResponse
{
    public string Token { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
}
