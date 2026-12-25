namespace ProyectoTCU.Contracts.Dtos;

/// <summary>
/// Grupo académico con sus niveles (respuesta). Alimenta tanto el listado agrupado
/// del panel como el desplegable de grupos en los formularios.
/// </summary>
public class GrupoAcademicoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public List<NivelAcademicoDto> Niveles { get; set; } = new();
}
