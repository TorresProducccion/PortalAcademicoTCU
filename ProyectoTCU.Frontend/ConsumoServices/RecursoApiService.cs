using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>Estado de una operación sobre un recurso (para mapear 200/403/404/400 a la acción del MVC).</summary>
public enum EstadoRecurso { Ok, NoEncontrado, Prohibido, Error }

public sealed record RecursoResultado(EstadoRecurso Estado, string? Error = null);

/// <summary>
/// Cliente HTTP del módulo Recursos (consume `ProyectoTCU.API`). El binario se envía como
/// multipart; los metadatos van en `RecursoRequest`. La API guarda/borra el archivo en la
/// carpeta App_Data compartida y aplica la autorización resource-based.
/// </summary>
public interface IRecursoApiService
{
    Task<IReadOnlyList<RecursoDto>> ListarAsync(CancellationToken ct = default);
    Task<(RecursoDto? Dto, EstadoRecurso Estado)> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(RecursoRequest meta, IFormFile archivo, CancellationToken ct = default);
    Task<RecursoResultado> ActualizarAsync(int id, RecursoRequest meta, IFormFile? archivo, CancellationToken ct = default);
    Task<RecursoResultado> EliminarAsync(int id, CancellationToken ct = default);
    Task<RecursoResultado> RestaurarAsync(int id, CancellationToken ct = default);
    Task<RecursoResultado> EliminarDefinitivoAsync(int id, CancellationToken ct = default);
}

public class RecursoApiService : IRecursoApiService
{
    private readonly HttpClient _http;

    public RecursoApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<RecursoDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<RecursoDto>>("api/recursos", ct) ?? new List<RecursoDto>();

    public async Task<(RecursoDto?, EstadoRecurso)> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/recursos/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return (null, EstadoRecurso.NoEncontrado);
        if (resp.StatusCode == HttpStatusCode.Forbidden) return (null, EstadoRecurso.Prohibido);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<RecursoDto>(cancellationToken: ct), EstadoRecurso.Ok);
    }

    public async Task<string?> CrearAsync(RecursoRequest meta, IFormFile archivo, CancellationToken ct = default)
    {
        using var content = ConstruirContenido(meta, archivo);
        var resp = await _http.PostAsync("api/recursos", content, ct);
        return resp.IsSuccessStatusCode ? null : await LeerErrorAsync(resp, ct);
    }

    public async Task<RecursoResultado> ActualizarAsync(int id, RecursoRequest meta, IFormFile? archivo, CancellationToken ct = default)
    {
        using var content = ConstruirContenido(meta, archivo);
        var resp = await _http.PutAsync($"api/recursos/{id}", content, ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<RecursoResultado> EliminarAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/recursos/{id}", ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<RecursoResultado> RestaurarAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.PostAsync($"api/recursos/{id}/restaurar", null, ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<RecursoResultado> EliminarDefinitivoAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/recursos/{id}/definitivo", ct);
        return await MapearResultadoAsync(resp, ct);
    }

    /// <summary>Arma el multipart: metadatos como campos + el PDF (si lo hay) como archivo.</summary>
    private static MultipartFormDataContent ConstruirContenido(RecursoRequest meta, IFormFile? archivo)
    {
        var content = new MultipartFormDataContent
        {
            { new StringContent(meta.Nombre ?? string.Empty), "Nombre" }
        };
        if (meta.CompaniaId.HasValue) content.Add(new StringContent(meta.CompaniaId.Value.ToString()), "CompaniaId");
        if (meta.CategoriaId.HasValue) content.Add(new StringContent(meta.CategoriaId.Value.ToString()), "CategoriaId");
        if (meta.NivelAcademicoId.HasValue) content.Add(new StringContent(meta.NivelAcademicoId.Value.ToString()), "NivelAcademicoId");
        if (meta.PublicacionId.HasValue) content.Add(new StringContent(meta.PublicacionId.Value.ToString()), "PublicacionId");

        if (archivo is not null)
        {
            var fileContent = new StreamContent(archivo.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(archivo.ContentType) ? "application/pdf" : archivo.ContentType);
            content.Add(fileContent, "Archivo", archivo.FileName);
        }
        return content;
    }

    private static async Task<RecursoResultado> MapearResultadoAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return new RecursoResultado(EstadoRecurso.Ok);
        return resp.StatusCode switch
        {
            HttpStatusCode.NotFound => new RecursoResultado(EstadoRecurso.NoEncontrado),
            HttpStatusCode.Forbidden => new RecursoResultado(EstadoRecurso.Prohibido),
            _ => new RecursoResultado(EstadoRecurso.Error, await LeerErrorAsync(resp, ct))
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
