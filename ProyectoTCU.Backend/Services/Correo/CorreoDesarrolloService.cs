using Microsoft.Extensions.Logging;

namespace ProyectoTCU.Backend.Services.Correo;

/// <summary>
/// Canal de correo para desarrollo: no envía nada, escribe el correo completo
/// en el log (incluido el enlace de activación) para poder probar el flujo
/// sin credenciales de Gmail. Se registra automáticamente cuando la sección
/// "Gmail" de la configuración está vacía.
/// </summary>
public class CorreoDesarrolloService : IServicioCorreo
{
    private readonly ILogger<CorreoDesarrolloService> _logger;

    public CorreoDesarrolloService(ILogger<CorreoDesarrolloService> logger) => _logger = logger;

    public Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        _logger.LogWarning(
            "CORREO (modo desarrollo, Gmail no configurado) Para: {Destinatario} | Asunto: {Asunto} | Cuerpo: {Cuerpo}",
            destinatario, asunto, cuerpoHtml);
        return Task.CompletedTask;
    }
}
