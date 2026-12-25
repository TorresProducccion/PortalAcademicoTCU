using Microsoft.AspNetCore.Identity;

namespace ProyectoTCU.Backend.Models.Identity;

/// <summary>
/// Rol del sistema. Extiende IdentityRole para permitir una descripción.
/// </summary>
public class ApplicationRole : IdentityRole
{
    public ApplicationRole() { }

    public ApplicationRole(string roleName) : base(roleName) { }

    public string? Descripcion { get; set; }
}
