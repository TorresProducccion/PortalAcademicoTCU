namespace ProyectoTCU.Contracts.Dtos;

/// <summary>
/// Usuario expuesto por la API (respuesta). El estado viaja como int (valor del enum
/// EstadoCuenta del dominio) para que Contracts no dependa del Backend.
/// </summary>
public class UsuarioDto
{
    public string Id { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    /// <summary>Valor entero de EstadoCuenta (0 PendienteActivacion, 1 Activo, 2 Inactivo, 3 PendienteAprobacion, 4 Rechazado).</summary>
    public int Estado { get; set; }
    public string? Rol { get; set; }
    /// <summary>Nombres de las compañías asignadas (para el listado).</summary>
    public List<string> Companias { get; set; } = new();
    /// <summary>Ids de las compañías asignadas (para el formulario de edición).</summary>
    public List<int> CompaniaIds { get; set; } = new();
}
