namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Publicación expuesta por la API (respuesta). Los binarios (portada/PDF) NO viajan aquí.</summary>
public class PublicacionDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string? Contenido { get; set; }
    public bool Destacada { get; set; }
    /// <summary>Valor entero de EstadoPublicacion (0 Borrador, 1 Pendiente, 2 Publicado, 3 Rechazado, 4 Archivado).</summary>
    public int Estado { get; set; }
    public DateTime FechaCreacion { get; set; }

    public int? CompaniaId { get; set; }
    public string? CompaniaNombre { get; set; }
    public int? CategoriaId { get; set; }
    public string? CategoriaNombre { get; set; }
    public string? CategoriaColor { get; set; }
    public int? NivelAcademicoId { get; set; }
    public string? NivelNombre { get; set; }
    public string? AutorNombre { get; set; }

    /// <summary>True si tiene imagen de portada (para mostrarla en edición).</summary>
    public bool TienePortada { get; set; }
    /// <summary>Nombre original del PDF adjunto (para mostrarlo en edición); null si no hay.</summary>
    public string? PdfNombreOriginal { get; set; }

    // --- Borrado lógico (papelera) ---
    /// <summary>True si está en la papelera (solo la verá el Admin en su listado).</summary>
    public bool Eliminada { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string? EliminadaPorNombre { get; set; }
}
