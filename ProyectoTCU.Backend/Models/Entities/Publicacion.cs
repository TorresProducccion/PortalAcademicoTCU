using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Publicación académica (módulo núcleo de contenido).
/// </summary>
public class Publicacion
{
    public int Id { get; set; }

    public string Titulo { get; set; } = string.Empty;

    /// <summary>Identificador amigable para URL; único. Lo genera el servicio.</summary>
    public string Slug { get; set; } = string.Empty;

    public string? Resumen { get; set; }

    public string? Contenido { get; set; }

    // Llaves foráneas reales a los catálogos. Nullable en BD por compatibilidad
    // con registros previos; la aplicación las exige al crear/editar.
    public int? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public int? NivelAcademicoId { get; set; }
    public NivelAcademico? Nivel { get; set; }

    public EstadoPublicacion Estado { get; set; } = EstadoPublicacion.Borrador;

    // Compañía dueña del contenido (multi-tenant). Nullable en BD por compatibilidad
    // con registros previos; la aplicación la exige al crear/editar.
    public int? CompaniaId { get; set; }
    public Compania? Compania { get; set; }

    public bool Destacada { get; set; }

    public int Lecturas { get; set; }

    // Autor: relación con el usuario de Identity.
    public string? AutorId { get; set; }
    public ApplicationUser? Autor { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaPublicacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }

    // Archivos opcionales: se guardan fuera del webroot y se sirven por ContenidoController.
    // Nullable por compatibilidad: las publicaciones existentes quedan sin portada ni PDF.
    /// <summary>Nombre físico de la imagen de portada (GUID.ext); null = sin portada.</summary>
    public string? PortadaArchivo { get; set; }
    /// <summary>Nombre físico del PDF adjunto (GUID.pdf); null = sin PDF.</summary>
    public string? PdfArchivo { get; set; }
    /// <summary>Nombre original del PDF (para la descarga).</summary>
    public string? PdfNombreOriginal { get; set; }

    // --- Borrado lógico (papelera) ---
    /// <summary>
    /// True si la publicación está en la papelera. Un filtro global de EF la oculta de
    /// TODAS las consultas (portal y paneles); solo el Admin la ve (con IgnoreQueryFilters)
    /// para restaurarla o eliminarla definitivamente.
    /// </summary>
    public bool Eliminada { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    /// <summary>Usuario que la envió a la papelera (Tutor/Coordinador/Admin).</summary>
    public string? EliminadaPorId { get; set; }
    public ApplicationUser? EliminadaPor { get; set; }
}
