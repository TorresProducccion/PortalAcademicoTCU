using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Services;

/// <summary>
/// Datos de entrada para crear o actualizar una publicación (DTO de escritura).
/// </summary>
public class PublicacionInput
{
    public string Titulo { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string? Contenido { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public EstadoPublicacion Estado { get; set; } = EstadoPublicacion.Borrador;
    public bool Destacada { get; set; }
    public string? AutorId { get; set; }
    public int? CompaniaId { get; set; }

    // --- Archivos (los resuelve el controlador; el servicio los almacena vía IAlmacenArchivos) ---
    public Stream? PortadaContenido { get; set; }
    public string? PortadaExtension { get; set; }
    public bool QuitarPortada { get; set; }

    public Stream? PdfContenido { get; set; }
    public string? PdfNombreOriginal { get; set; }
    public bool QuitarPdf { get; set; }
}
