using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>
/// Cliente HTTP del módulo Categorías (consume `ProyectoTCU.API`). Espejo de las
/// operaciones que el controlador MVC necesita; devuelve DTOs de `Contracts`.
/// </summary>
public interface ICategoriaApiService
{
    Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct = default);
    Task<CategoriaDto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(CategoriaRequest req, CancellationToken ct = default);
    Task<string?> ActualizarAsync(int id, CategoriaRequest req, CancellationToken ct = default);
    Task<string?> DesactivarAsync(int id, CancellationToken ct = default);
    Task<string?> ReactivarAsync(int id, CancellationToken ct = default);
}

public class CategoriaApiService : ICategoriaApiService
{
    private readonly HttpClient _http;

    public CategoriaApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<CategoriaDto>>("api/categorias", ct) ?? new List<CategoriaDto>();

    public async Task<CategoriaDto?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/categorias/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CategoriaDto>(cancellationToken: ct);
    }

    public Task<string?> CrearAsync(CategoriaRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsJsonAsync("api/categorias", req, ct), ct);

    public Task<string?> ActualizarAsync(int id, CategoriaRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PutAsJsonAsync($"api/categorias/{id}", req, ct), ct);

    public Task<string?> DesactivarAsync(int id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/categorias/{id}/desactivar", null, ct), ct);

    public Task<string?> ReactivarAsync(int id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/categorias/{id}/reactivar", null, ct), ct);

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
