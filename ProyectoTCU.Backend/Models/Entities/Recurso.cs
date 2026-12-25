using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Recurso descargable (PDF). El archivo físico vive FUERA del webroot y se
/// entrega siempre a través del controlador (permite autorización y registro).
/// </summary>
public class Recurso
{
    public int Id { get; set; }

    /// <summary>Nombre visible en el portal.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Nombre original del archivo subido (para la descarga).</summary>
    public string NombreArchivo { get; set; } = string.Empty;

    /// <summary>Nombre físico en disco (GUID.pdf).</summary>
    public string RutaArchivo { get; set; } = string.Empty;

    public string TipoMime { get; set; } = "application/pdf";
    public long TamanoBytes { get; set; }

    public int? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public int? NivelAcademicoId { get; set; }
    public NivelAcademico? Nivel { get; set; }

    public int? CompaniaId { get; set; }
    public Compania? Compania { get; set; }

    // Asociación opcional a una publicación (simplificación 1:N del diseño N:N).
    public int? PublicacionId { get; set; }
    public Publicacion? Publicacion { get; set; }

    public string? SubidoPorId { get; set; }
    public ApplicationUser? SubidoPor { get; set; }

    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;

    // --- Borrado lógico (papelera) ---
    /// <summary>
    /// True = visible; false = en la papelera. Un filtro global de EF oculta los inactivos en
    /// TODAS las consultas (portal, descarga, panel de Tutor/Coordinador); el Admin usa
    /// IgnoreQueryFilters para verlos, restaurarlos o eliminarlos definitivamente.
    /// </summary>
    public bool Activo { get; set; } = true;
    public DateTime? FechaEliminacion { get; set; }
    /// <summary>Usuario que envió el recurso a la papelera.</summary>
    public string? EliminadoPorId { get; set; }
    public ApplicationUser? EliminadoPor { get; set; }
}

/// <summary>Bitácora de descargas (quién descargó qué; null = anónimo).</summary>
public class Descarga
{
    public long Id { get; set; }

    public int RecursoId { get; set; }
    public Recurso? Recurso { get; set; }

    public string? UsuarioId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string? DireccionIp { get; set; }
}
