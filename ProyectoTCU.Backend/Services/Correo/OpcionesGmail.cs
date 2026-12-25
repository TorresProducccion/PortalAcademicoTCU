namespace ProyectoTCU.Backend.Services.Correo;

/// <summary>
/// Configuración de la API de Gmail (sección "Gmail" de appsettings / User Secrets).
/// Si falta configuración, el sistema usa el canal de desarrollo (log).
/// </summary>
public class OpcionesGmail
{
    public const string Seccion = "Gmail";

    /// <summary>Cuenta Gmail remitente (la dueña del refresh token).</summary>
    public string? Remitente { get; set; }

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? RefreshToken { get; set; }

    public bool EstaConfigurado =>
        !string.IsNullOrWhiteSpace(Remitente) &&
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret) &&
        !string.IsNullOrWhiteSpace(RefreshToken);
}
