using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>
/// Cliente HTTP del módulo Compañías (consume `ProyectoTCU.API`). Espejo de las
/// operaciones que el controlador MVC necesita (CRUD + borrado lógico + miembros).
/// </summary>
public interface ICompaniaApiService
{
    Task<IReadOnlyList<CompaniaDto>> ListarAsync(CancellationToken ct = default);
    Task<CompaniaDto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(CompaniaRequest req, CancellationToken ct = default);
    Task<string?> ActualizarAsync(int id, CompaniaRequest req, CancellationToken ct = default);
    Task<string?> DesactivarAsync(int id, CancellationToken ct = default);
    Task<string?> ReactivarAsync(int id, CancellationToken ct = default);
    Task<CompaniaMiembrosDto?> ObtenerMiembrosAsync(int id, CancellationToken ct = default);
    Task<string?> AsignarUsuarioAsync(int id, string usuarioId, CancellationToken ct = default);
    Task<string?> QuitarUsuarioAsync(int id, string usuarioId, CancellationToken ct = default);
}

public class CompaniaApiService : ICompaniaApiService
{
    private readonly HttpClient _http;

    public CompaniaApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<CompaniaDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<CompaniaDto>>("api/companias", ct) ?? new List<CompaniaDto>();

    public async Task<CompaniaDto?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/companias/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CompaniaDto>(cancellationToken: ct);
    }

    public Task<string?> CrearAsync(CompaniaRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsJsonAsync("api/companias", req, ct), ct);

    public Task<string?> ActualizarAsync(int id, CompaniaRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PutAsJsonAsync($"api/companias/{id}", req, ct), ct);

    public Task<string?> DesactivarAsync(int id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/companias/{id}/desactivar", null, ct), ct);

    public Task<string?> ReactivarAsync(int id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/companias/{id}/reactivar", null, ct), ct);

    public async Task<CompaniaMiembrosDto?> ObtenerMiembrosAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/companias/{id}/miembros", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CompaniaMiembrosDto>(cancellationToken: ct);
    }

    public Task<string?> AsignarUsuarioAsync(int id, string usuarioId, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsJsonAsync($"api/companias/{id}/miembros", usuarioId, ct), ct);

    public Task<string?> QuitarUsuarioAsync(int id, string usuarioId, CancellationToken ct = default) =>
        InterpretarAsync(_http.DeleteAsync($"api/companias/{id}/miembros/{Uri.EscapeDataString(usuarioId)}", ct), ct);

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
