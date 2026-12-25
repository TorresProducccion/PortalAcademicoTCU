namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Agrupador de niveles académicos (Primaria, Secundaria, Universidad, Idiomas).
/// Catálogo estable: se siembra por datos y no tiene CRUD propio por ahora.
/// </summary>
public class GrupoAcademico
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public int Orden { get; set; }

    public ICollection<NivelAcademico> Niveles { get; set; } = new List<NivelAcademico>();
}
