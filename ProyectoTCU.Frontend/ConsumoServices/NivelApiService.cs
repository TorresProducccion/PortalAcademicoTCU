using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>
/// Cliente HTTP del módulo Niveles académicos (consume `ProyectoTCU.API`). Espejo de
/// las operaciones que el controlador MVC necesita; devuelve DTOs de `Contracts`.
/// </summary>
public interface INivelApiService
{
    Task<IReadOnlyList<GrupoAcademicoDto>> ListarGruposConNivelesAsync(CancellationToken ct = default);
    Task<NivelAcademicoDto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(NivelAcademicoRequest req, CancellationToken ct = default);
    Task<string?> ActualizarAsync(int id, NivelAcademicoRequest req, CancellationToken ct = default);
    Task<string?> EliminarAsync(int id, CancellationToken ct = default);
}

public class NivelApiService : INivelApiService
{
    private readonly HttpClient _http;

    public NivelApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<GrupoAcademicoDto>> ListarGruposConNivelesAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<GrupoAcademicoDto>>("api/niveles/grupos", ct) ?? new List<GrupoAcademicoDto>();

    public async Task<NivelAcademicoDto?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/niveles/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<NivelAcademicoDto>(cancellationToken: ct);
    }

    public Task<string?> CrearAsync(NivelAcademicoRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsJsonAsync("api/niveles", req, ct), ct);

    public Task<string?> ActualizarAsync(int id, NivelAcademicoRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PutAsJsonAsync($"api/niveles/{id}", req, ct), ct);

    public Task<string?> EliminarAsync(int id, CancellationToken ct = default) =>
        InterpretarAsync(_http.DeleteAsync($"api/niveles/{id}", ct), ct);

    /// <summary>Devuelve null si fue OK, o el mensaje de error de negocio que envía la API.</summary>
    private static async Task<string?> InterpretarAsync(Task<HttpResponseMessage> envio, CancellationToken ct)
    {
        var resp = await envio;
        if (resp.IsSuccessStatusCode) return null;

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
