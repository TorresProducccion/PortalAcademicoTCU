namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Compañía expuesta por la API (respuesta).</summary>
public class CompaniaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activa { get; set; }
    /// <summary>Cantidad de usuarios asignados (para el listado).</summary>
    public int Miembros { get; set; }
}
