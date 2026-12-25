using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class PublicacionDetalleViewModel
{
    public Publicacion Publicacion { get; set; } = null!;
    public IReadOnlyList<RevisionPublicacion> Historial { get; set; } = Array.Empty<RevisionPublicacion>();

    /// <summary>Puede enviar a aprobación (estado Borrador/Rechazado).</summary>
    public bool PuedeEnviar { get; set; }

    /// <summary>Puede aprobar/rechazar (estado Pendiente y rol Coordinador/Administrador).</summary>
    public bool PuedeRevisar { get; set; }
}
