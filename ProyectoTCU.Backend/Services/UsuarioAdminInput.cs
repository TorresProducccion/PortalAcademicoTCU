namespace ProyectoTCU.Backend.Services;

/// <summary>Datos para crear o actualizar un usuario desde el panel del Administrador.</summary>
public class UsuarioAdminInput
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public List<int> CompaniaIds { get; set; } = new();
}

/// <summary>Datos del auto-registro público (siempre crea cuentas de rol Lector).</summary>
public class RegistroInput
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>Fila del listado de usuarios (usuario + rol + compañías).</summary>
public class UsuarioListadoDto
{
    public Models.Identity.ApplicationUser Usuario { get; set; } = null!;
    public string? Rol { get; set; }
    public List<string> Companias { get; set; } = new();
}
