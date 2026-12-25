namespace ProyectoTCU.Contracts.Requests;

/// <summary>Datos para crear o actualizar un usuario desde el panel del Administrador.</summary>
public class UsuarioRequest
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public List<int> CompaniaIds { get; set; } = new();
}
