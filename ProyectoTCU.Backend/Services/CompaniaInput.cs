namespace ProyectoTCU.Backend.Services;

/// <summary>Datos de entrada para crear o actualizar una compañía.</summary>
public class CompaniaInput
{
    public string Nombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activa { get; set; } = true;
}
