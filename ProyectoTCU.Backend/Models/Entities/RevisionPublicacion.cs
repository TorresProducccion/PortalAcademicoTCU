using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Historial del flujo editorial: cada envío, aprobación o rechazo de una
/// publicación, con quién lo hizo y el motivo (obligatorio al rechazar).
/// </summary>
public class RevisionPublicacion
{
    public int Id { get; set; }

    public int PublicacionId { get; set; }
    public Publicacion? Publicacion { get; set; }

    public string? RevisorId { get; set; }
    public ApplicationUser? Revisor { get; set; }

    public AccionRevision Accion { get; set; }

    public EstadoPublicacion EstadoAnterior { get; set; }
    public EstadoPublicacion EstadoNuevo { get; set; }

    public string? Motivo { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
