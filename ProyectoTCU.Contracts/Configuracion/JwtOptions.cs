namespace ProyectoTCU.Contracts.Configuracion;

/// <summary>
/// Configuración del JWT, compartida entre el MVC (emisor del token, en fases
/// posteriores) y la API (validador). La MISMA clave, Issuer y Audience deben
/// configurarse en ambos proyectos para que los tokens emitidos por el MVC sean
/// válidos en la API.
/// </summary>
public class JwtOptions
{
    /// <summary>Nombre de la sección en appsettings / User Secrets.</summary>
    public const string Seccion = "Jwt";

    /// <summary>
    /// Clave de respaldo SOLO para Development cuando 'Jwt:Key' no está configurada (p. ej. si
    /// el IDE no carga User Secrets). La usan AMBOS proyectos, así el MVC firma y la API valida
    /// con la misma clave. En producción NO se usa: si falta 'Jwt:Key', el arranque falla.
    /// No es un secreto real (clave de firma de desarrollo), equivalente a la contraseña admin
    /// sembrada para dev. Para uso normal, configura 'Jwt:Key' en User Secrets (gana sobre esto).
    /// </summary>
    public const string DevFallbackKey = "DEV-ONLY-ProyectoTCU-clave-de-firma-local-no-usar-en-produccion-0123456789";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    /// <summary>Clave simétrica de firma (HS256). Debe tener al menos 32 caracteres.</summary>
    public string Key { get; set; } = string.Empty;
}
