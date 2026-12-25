using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ProyectoTCU.Backend.Services.Correo;

/// <summary>
/// Envío de correos mediante la API de Gmail (OAuth2 con refresh token).
/// Requiere la sección "Gmail" configurada (ClientId, ClientSecret, RefreshToken, Remitente).
/// </summary>
public class CorreoGmailService : IServicioCorreo
{
    private readonly OpcionesGmail _opciones;
    private readonly ILogger<CorreoGmailService> _logger;

    public CorreoGmailService(IOptions<OpcionesGmail> opciones, ILogger<CorreoGmailService> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        var flujo = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = _opciones.ClientId,
                ClientSecret = _opciones.ClientSecret
            },
            Scopes = new[] { GmailService.Scope.GmailSend }
        });

        var credencial = new UserCredential(flujo, _opciones.Remitente,
            new TokenResponse { RefreshToken = _opciones.RefreshToken });

        using var servicio = new GmailService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credencial,
            // Solo ASCII: este valor viaja en el header User-Agent (la "ñ" lo rompe).
            ApplicationName = "ElNinoYLaBola"
        });

        // Mensaje MIME mínimo (HTML) codificado en Base64Url, como exige la API.
        var asuntoCodificado = $"=?UTF-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(asunto))}?=";
        var mime =
            $"From: {_opciones.Remitente}\r\n" +
            $"To: {destinatario}\r\n" +
            $"Subject: {asuntoCodificado}\r\n" +
            "MIME-Version: 1.0\r\n" +
            "Content-Type: text/html; charset=UTF-8\r\n\r\n" +
            cuerpoHtml;

        var mensaje = new Message
        {
            Raw = Convert.ToBase64String(Encoding.UTF8.GetBytes(mime))
                .Replace('+', '-').Replace('/', '_').TrimEnd('=')
        };

        var enviado = await servicio.Users.Messages.Send(mensaje, "me").ExecuteAsync(ct);

        _logger.LogInformation("Correo enviado por Gmail API a {Destinatario} (Id: {MensajeId})",
            destinatario, enviado.Id);
    }
}
