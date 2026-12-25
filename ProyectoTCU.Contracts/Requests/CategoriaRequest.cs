namespace ProyectoTCU.Contracts.Requests;

/// <summary>Datos para crear/actualizar una categoría (request hacia la API).</summary>
public class CategoriaRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public string Color { get; set; } = "azul";
    public bool Activa { get; set; } = true;
}
