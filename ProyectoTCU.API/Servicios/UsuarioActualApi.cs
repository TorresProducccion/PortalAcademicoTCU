using System.Security.Claims;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Identity;

namespace ProyectoTCU.API.Servicios;

/// <summary>
/// Implementación de <see cref="IUsuarioActual"/> para la API: lee la identidad del
/// principal del JWT (HttpContext.User). Espejo de la del MVC, pero la fuente es el
/// token Bearer en lugar de la cookie. Los tipos de claim coinciden (NameIdentifier,
/// Role, "compania_id", "nombre_completo") porque el MVC los emite tal cual.
/// </summary>
public class UsuarioActualApi : IUsuarioActual
{
    private readonly IHttpContextAccessor _accessor;

    public UsuarioActualApi(IHttpContextAccessor accessor) => _accessor = accessor;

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
