namespace ProyectoTCU.Contracts.Requests;

/// <summary>Datos para crear/actualizar una compañía (request hacia la API).</summary>
public class CompaniaRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activa { get; set; } = true;
}
