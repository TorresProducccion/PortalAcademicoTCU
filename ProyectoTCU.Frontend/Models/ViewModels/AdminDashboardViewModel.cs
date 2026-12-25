using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Frontend.Models.ViewModels;

/// <summary>
/// Métricas del panel de resumen del Administrador. Todos los indicadores provienen
/// de datos reales.
/// </summary>
public class AdminDashboardViewModel
{
    public int TotalUsuarios { get; set; }
    public int TotalPublicaciones { get; set; }

    /// <summary>Usuarios autoregistrados a la espera de aprobación del Administrador.</summary>
    public int TotalPendientes { get; set; }

    public int TotalComentarios { get; set; }

    /// <summary>Publicaciones en estado Pendiente (cola del flujo editorial).</summary>
    public int TotalAprobacionesPendientes { get; set; }

    /// <summary>Últimas publicaciones creadas (todas las compañías).</summary>
    public IReadOnlyList<Publicacion> PublicacionesRecientes { get; set; } = Array.Empty<Publicacion>();

    /// <summary>Publicaciones a la espera de aprobación editorial.</summary>
    public IReadOnlyList<Publicacion> AprobacionesPendientes { get; set; } = Array.Empty<Publicacion>();
}
