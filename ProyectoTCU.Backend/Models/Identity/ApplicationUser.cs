using Microsoft.AspNetCore.Identity;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Models.Identity;

/// <summary>
/// Usuario del sistema. Extiende IdentityUser con campos de negocio del portal.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;

    public EstadoCuenta Estado { get; set; } = EstadoCuenta.Activo;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaActivacion { get; set; }

    public DateTime? UltimoAcceso { get; set; }
}
