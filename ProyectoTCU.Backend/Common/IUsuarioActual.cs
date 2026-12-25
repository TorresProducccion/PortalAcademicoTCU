namespace ProyectoTCU.Backend.Common;

/// <summary>
/// Abstracción del usuario autenticado actual. La implementación vive en el
/// Frontend (lee el HttpContext); el Backend solo consume la interfaz.
/// </summary>
public interface IUsuarioActual
{
    string? UsuarioId { get; }
    string? NombreUsuario { get; }
    string? DireccionIp { get; }
    bool EsAdministrador { get; }
    bool EsCoordinador { get; }

    /// <summary>Ids de las compañías asignadas al usuario (claims "compania_id").</summary>
    IReadOnlyCollection<int> CompaniaIds { get; }
}
