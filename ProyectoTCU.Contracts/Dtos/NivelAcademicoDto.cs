namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Nivel académico expuesto por la API (respuesta).</summary>
public class NivelAcademicoDto
{
    public int Id { get; set; }
    public int GrupoAcademicoId { get; set; }
    /// <summary>Nombre del grupo al que pertenece (informativo; puede venir vacío en el listado agrupado).</summary>
    public string? GrupoNombre { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; }
}
