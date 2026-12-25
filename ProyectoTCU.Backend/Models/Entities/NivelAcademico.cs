namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>Nivel académico concreto (Sexto, Sétimo, Inglés B1…), dentro de un grupo.</summary>
public class NivelAcademico
{
    public int Id { get; set; }

    public int GrupoAcademicoId { get; set; }
    public GrupoAcademico? Grupo { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;
}
