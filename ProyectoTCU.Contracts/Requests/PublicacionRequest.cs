namespace ProyectoTCU.Contracts.Requests;

/// <summary>
/// Metadatos para crear/actualizar una publicación. Los archivos (portada/PDF) NO van
/// aquí: viajan como parte del multipart. `Estado` es int (valor de EstadoPublicacion);
/// la API lo ignora/fuerza para roles no administradores.
/// </summary>
public class PublicacionRequest
{
    public string Titulo { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string? Contenido { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int Estado { get; set; }
    public bool Destacada { get; set; }
    public int? CompaniaId { get; set; }
    public bool QuitarPortada { get; set; }
    public bool QuitarPdf { get; set; }
}
