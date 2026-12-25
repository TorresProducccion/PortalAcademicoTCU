namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Compañía u organización del portal (raíz del modelo multi-tenant).
/// </summary>
public class Compania
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Código corto único (p. ej. "ENB").</summary>
    public string Codigo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public bool Activa { get; set; } = true;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public ICollection<UsuarioCompania> Usuarios { get; set; } = new List<UsuarioCompania>();
}
