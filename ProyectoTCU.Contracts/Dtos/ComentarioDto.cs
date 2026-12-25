namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Comentario expuesto por la API para moderación (respuesta).</summary>
public class ComentarioDto
{
    public int Id { get; set; }
    public string? UsuarioNombre { get; set; }
    public string? PublicacionTitulo { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    /// <summary>Valor entero de EstadoComentario (0 Visible, 1 Oculto).</summary>
    public int Estado { get; set; }
}
