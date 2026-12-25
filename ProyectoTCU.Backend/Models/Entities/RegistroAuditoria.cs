namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Bitácora global de acciones sensibles (auditoría de negocio).
/// Es distinta del logging técnico: registra QUIÉN hizo QUÉ y CUÁNDO.
/// </summary>
public class RegistroAuditoria
{
    public long Id { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public string? UsuarioId { get; set; }

    /// <summary>Nombre/correo del usuario al momento de la acción (desnormalizado).</summary>
    public string? UsuarioNombre { get; set; }

    /// <summary>Acción realizada: Crear, Actualizar, Eliminar, InicioSesion, etc.</summary>
    public string Accion { get; set; } = string.Empty;

    /// <summary>Entidad o módulo afectado: Publicacion, Compania, Sesion…</summary>
    public string Entidad { get; set; } = string.Empty;

    public string? EntidadId { get; set; }

    public string? Detalle { get; set; }

    public string? DireccionIp { get; set; }
}
