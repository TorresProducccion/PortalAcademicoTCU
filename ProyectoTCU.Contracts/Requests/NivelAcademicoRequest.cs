namespace ProyectoTCU.Contracts.Requests;

/// <summary>Datos para crear/actualizar un nivel académico (request hacia la API).</summary>
public class NivelAcademicoRequest
{
    public int GrupoAcademicoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}
