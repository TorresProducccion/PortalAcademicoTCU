using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>Estado de una operación de aprobación (mapea 200/403/404/400).</summary>
public enum EstadoAprobacionApi { Ok, NoEncontrado, Prohibido, Error }

public sealed record AprobacionResultado(EstadoAprobacionApi Estado, string? Error = null);

/// <summary>
/// Cliente HTTP de la bandeja de aprobaciones (consume `ProyectoTCU.API`). El alcance por
/// compañía y la autorización resource-based los aplica la API; el correo al autor lo envía
/// el servicio de dominio con la `UrlDetalle` que arma el MVC.
/// </summary>
public interface IAprobacionApiService
{
    Task<IReadOnlyList<PublicacionDto>> PendientesAsync(CancellationToken ct = default);
    Task<AprobacionResultado> AprobarAsync(int id, string? urlDetalle, CancellationToken ct = default);
    Task<AprobacionResultado> RechazarAsync(int id, string motivo, string? urlDetalle, CancellationToken ct = default);
}

public class AprobacionApiService : IAprobacionApiService
{
    private readonly HttpClient _http;

    public AprobacionApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<PublicacionDto>> PendientesAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<PublicacionDto>>("api/aprobaciones", ct) ?? new List<PublicacionDto>();

    public Task<AprobacionResultado> AprobarAsync(int id, string? urlDetalle, CancellationToken ct = default) =>
        MapearAsync(_http.PostAsJsonAsync($"api/aprobaciones/{id}/aprobar", new ResolucionRequest { UrlDetalle = urlDetalle }, ct), ct);

    public Task<AprobacionResultado> RechazarAsync(int id, string motivo, string? urlDetalle, CancellationToken ct = default) =>
        MapearAsync(_http.PostAsJsonAsync($"api/aprobaciones/{id}/rechazar", new ResolucionRequest { Motivo = motivo, UrlDetalle = urlDetalle }, ct), ct);

    private static async Task<AprobacionResultado> MapearAsync(Task<HttpResponseMessage> envio, CancellationToken ct)
    {
        var resp = await envio;
        if (resp.IsSuccessStatusCode) return new AprobacionResultado(EstadoAprobacionApi.Ok);
        return resp.StatusCode switch
        {
            HttpStatusCode.NotFound => new AprobacionResultado(EstadoAprobacionApi.NoEncontrado),
            HttpStatusCode.Forbidden => new AprobacionResultado(EstadoAprobacionApi.Prohibido),
            _ => new AprobacionResultado(EstadoAprobacionApi.Error, await LeerErrorAsync(resp, ct))
        };
    }

    private static async Task<string?> LeerErrorAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            try
            {
                var cuerpo = await resp.Content.ReadFromJsonAsync<RespuestaError>(cancellationToken: ct);
                if (!string.IsNullOrWhiteSpace(cuerpo?.Error)) return cuerpo!.Error;
            }
            catch { /* cuerpo no esperado */ }
        }
        return $"El servicio respondió {(int)resp.StatusCode}.";
    }

    private sealed record RespuestaError(string? Error);
}
