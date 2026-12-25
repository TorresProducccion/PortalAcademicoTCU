namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>Categoría temática del contenido (Matemáticas, Ciencias, Inglés…).</summary>
public class Categoria
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Clase de Bootstrap Icons para la UI (p. ej. "bi-calculator").</summary>
    public string? Icono { get; set; }

    /// <summary>Variante visual del badge: "azul" o "verde".</summary>
    public string Color { get; set; } = "azul";

    public bool Activa { get; set; } = true;
}
