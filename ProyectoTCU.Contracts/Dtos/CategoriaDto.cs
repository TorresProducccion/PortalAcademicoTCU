namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Categoría expuesta por la API (respuesta).</summary>
public class CategoriaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public string Color { get; set; } = "azul";
    public bool Activa { get; set; }
    /// <summary>Cantidad de publicaciones que usan la categoría.</summary>
    public int Publicaciones { get; set; }
}
