namespace ProyectoTCU.Contracts.Requests;

/// <summary>
/// Metadatos para crear/actualizar un recurso. El archivo PDF NO va aquí: viaja como
/// parte del multipart (el cliente del MVC lo adjunta aparte).
/// </summary>
public class RecursoRequest
{
    public string Nombre { get; set; } = string.Empty;
    public int? CompaniaId { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int? PublicacionId { get; set; }
}
