using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

public enum EstadoComentario
{
    Visible = 0,
    Oculto = 1
}

/// <summary>Comentario de un usuario autenticado sobre una publicación publicada.</summary>
public class Comentario
{
    public int Id { get; set; }

    public int PublicacionId { get; set; }
    public Publicacion? Publicacion { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    public string Contenido { get; set; } = string.Empty;

    public EstadoComentario Estado { get; set; } = EstadoComentario.Visible;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public string? ModeradoPorId { get; set; }
    public DateTime? FechaModeracion { get; set; }
}
