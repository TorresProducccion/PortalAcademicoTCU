namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Usuario miembro de una compañía (respuesta).</summary>
public class MiembroDto
{
    public string UsuarioId { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime FechaAsignacion { get; set; }
}

/// <summary>Usuario disponible para asignar a una compañía (respuesta).</summary>
public class UsuarioDisponibleDto
{
    public string Id { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
}

/// <summary>
/// Datos de la pantalla de miembros: la compañía + sus miembros + los usuarios
/// disponibles para asignar. Es el composite que necesita la acción Miembros del MVC.
/// </summary>
public class CompaniaMiembrosDto
{
    public CompaniaDto Compania { get; set; } = new();
    public List<MiembroDto> Miembros { get; set; } = new();
    public List<UsuarioDisponibleDto> Disponibles { get; set; } = new();
}
