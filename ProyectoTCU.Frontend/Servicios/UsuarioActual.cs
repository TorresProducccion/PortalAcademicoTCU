using System.Security.Claims;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Identity;

namespace ProyectoTCU.Frontend.Servicios;

/// <summary>
/// Implementación de <see cref="IUsuarioActual"/> que lee el HttpContext.
/// Es la fuente de identidad para la auditoría y las reglas por compañía.
/// </summary>
public class UsuarioActual : IUsuarioActual
{
    private readonly IHttpContextAccessor _accessor;

    public UsuarioActual(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public string? UsuarioId =>
        Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? NombreUsuario =>
        Principal?.FindFirstValue(FabricaClaimsCompania.ClaimNombreCompleto)
        ?? Principal?.Identity?.Name;

    public string? DireccionIp =>
        _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public bool EsAdministrador =>
        Principal?.IsInRole("Administrador") == true;

    public bool EsCoordinador =>
        Principal?.IsInRole("Coordinador") == true;

    public IReadOnlyCollection<int> CompaniaIds =>
        Principal?.FindAll(FabricaClaimsCompania.ClaimCompaniaId)
            .Select(c => int.TryParse(c.Value, out var id) ? id : (int?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList()
        ?? (IReadOnlyCollection<int>)Array.Empty<int>();
}
