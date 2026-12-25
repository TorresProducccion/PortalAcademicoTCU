namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Recurso (PDF) expuesto por la API (respuesta). El binario NO viaja aquí.</summary>
public class RecursoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string NombreArchivo { get; set; } = string.Empty;
    public int? CompaniaId { get; set; }
    public string? CompaniaNombre { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int? PublicacionId { get; set; }
    public string? PublicacionTitulo { get; set; }
    public long TamanoBytes { get; set; }

    // --- Borrado lógico (papelera) ---
    /// <summary>True si está en la papelera (solo lo verá el Admin en su listado).</summary>
    public bool Eliminado { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string? EliminadoPorNombre { get; set; }
}
