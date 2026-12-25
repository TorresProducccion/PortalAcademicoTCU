using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>Estado de una operación de moderación (mapea 200/403/404/400).</summary>
public enum EstadoComentarioApi { Ok, NoEncontrado, Prohibido, Error }

public sealed record ComentarioResultado(EstadoComentarioApi Estado, string? Error = null);

/// <summary>
/// Cliente HTTP de la moderación de Comentarios (consume `ProyectoTCU.API`). El listado y
/// la moderación se acotan por compañía del lado de la API; aquí solo se reenvía la acción.
/// </summary>
public interface IComentarioApiService
{
    Task<IReadOnlyList<ComentarioDto>> ListarAsync(CancellationToken ct = default);
    Task<ComentarioResultado> OcultarAsync(int id, CancellationToken ct = default);
    Task<ComentarioResultado> MostrarAsync(int id, CancellationToken ct = default);
}

public class ComentarioApiService : IComentarioApiService
{
    private readonly HttpClient _http;

    public ComentarioApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<ComentarioDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<ComentarioDto>>("api/comentarios", ct) ?? new List<ComentarioDto>();

    public async Task<ComentarioResultado> OcultarAsync(int id, CancellationToken ct = default) =>
        await MapearResultadoAsync(_http.PostAsync($"api/comentarios/{id}/ocultar", null, ct), ct);

    public async Task<ComentarioResultado> MostrarAsync(int id, CancellationToken ct = default) =>
        await MapearResultadoAsync(_http.PostAsync($"api/comentarios/{id}/mostrar", null, ct), ct);

    private static async Task<ComentarioResultado> MapearResultadoAsync(Task<HttpResponseMessage> envio, CancellationToken ct)
    {
        var resp = await envio;
        if (resp.IsSuccessStatusCode) return new ComentarioResultado(EstadoComentarioApi.Ok);
        return resp.StatusCode switch
        {
            HttpStatusCode.NotFound => new ComentarioResultado(EstadoComentarioApi.NoEncontrado),
            HttpStatusCode.Forbidden => new ComentarioResultado(EstadoComentarioApi.Prohibido),
            _ => new ComentarioResultado(EstadoComentarioApi.Error, await LeerErrorAsync(resp, ct))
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
