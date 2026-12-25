using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>Estado de una operación sobre una publicación (mapea 200/403/404/400).</summary>
public enum EstadoPublicacionApi { Ok, NoEncontrado, Prohibido, Error }

public sealed record PublicacionResultado(EstadoPublicacionApi Estado, string? Error = null);

/// <summary>
/// Cliente HTTP del módulo Publicaciones (consume `ProyectoTCU.API`). Los binarios
/// (portada + PDF) se envían como multipart; los metadatos van en `PublicacionRequest`.
/// La API guarda los archivos en la carpeta App_Data compartida y aplica la autorización
/// resource-based + el alcance por rol.
/// </summary>
public interface IPublicacionApiService
{
    Task<IReadOnlyList<PublicacionDto>> ListarAsync(CancellationToken ct = default);
    Task<(PublicacionDto? Dto, EstadoPublicacionApi Estado)> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(PublicacionRequest meta, IFormFile? portada, IFormFile? pdf, CancellationToken ct = default);
    Task<PublicacionResultado> ActualizarAsync(int id, PublicacionRequest meta, IFormFile? portada, IFormFile? pdf, CancellationToken ct = default);
    Task<PublicacionResultado> EliminarAsync(int id, CancellationToken ct = default);
    Task<PublicacionResultado> RestaurarAsync(int id, CancellationToken ct = default);
    Task<PublicacionResultado> EliminarDefinitivoAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<RevisionDto>> ObtenerHistorialAsync(int id, CancellationToken ct = default);
    Task<PublicacionResultado> EnviarAprobacionAsync(int id, CancellationToken ct = default);
}

public class PublicacionApiService : IPublicacionApiService
{
    private readonly HttpClient _http;

    public PublicacionApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<PublicacionDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<PublicacionDto>>("api/publicaciones", ct) ?? new List<PublicacionDto>();

    public async Task<(PublicacionDto?, EstadoPublicacionApi)> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/publicaciones/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return (null, EstadoPublicacionApi.NoEncontrado);
        if (resp.StatusCode == HttpStatusCode.Forbidden) return (null, EstadoPublicacionApi.Prohibido);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<PublicacionDto>(cancellationToken: ct), EstadoPublicacionApi.Ok);
    }

    public async Task<string?> CrearAsync(PublicacionRequest meta, IFormFile? portada, IFormFile? pdf, CancellationToken ct = default)
    {
        using var content = Construir(meta, portada, pdf);
        var resp = await _http.PostAsync("api/publicaciones", content, ct);
        return resp.IsSuccessStatusCode ? null : await LeerErrorAsync(resp, ct);
    }

    public async Task<PublicacionResultado> ActualizarAsync(int id, PublicacionRequest meta, IFormFile? portada, IFormFile? pdf, CancellationToken ct = default)
    {
        using var content = Construir(meta, portada, pdf);
        var resp = await _http.PutAsync($"api/publicaciones/{id}", content, ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<PublicacionResultado> EliminarAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/publicaciones/{id}", ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<PublicacionResultado> RestaurarAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.PostAsync($"api/publicaciones/{id}/restaurar", null, ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<PublicacionResultado> EliminarDefinitivoAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/publicaciones/{id}/definitivo", ct);
        return await MapearResultadoAsync(resp, ct);
    }

    public async Task<IReadOnlyList<RevisionDto>> ObtenerHistorialAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/publicaciones/{id}/historial", ct);
        if (!resp.IsSuccessStatusCode) return new List<RevisionDto>();
        return await resp.Content.ReadFromJsonAsync<List<RevisionDto>>(cancellationToken: ct) ?? new List<RevisionDto>();
    }

    public async Task<PublicacionResultado> EnviarAprobacionAsync(int id, CancellationToken ct = default)
    {
        var resp = await _http.PostAsync($"api/publicaciones/{id}/enviar-aprobacion", null, ct);
        return await MapearResultadoAsync(resp, ct);
    }

    /// <summary>Arma el multipart: metadatos como campos + portada/PDF (si los hay) como archivos.</summary>
    private static MultipartFormDataContent Construir(PublicacionRequest m, IFormFile? portada, IFormFile? pdf)
    {
        var c = new MultipartFormDataContent();
        void Campo(string nombre, string? valor) => c.Add(new StringContent(valor ?? string.Empty), nombre);

        Campo("Titulo", m.Titulo);
        if (m.Resumen is not null) Campo("Resumen", m.Resumen);
        if (m.Contenido is not null) Campo("Contenido", m.Contenido);
        if (m.CategoriaId.HasValue) Campo("CategoriaId", m.CategoriaId.Value.ToString());
        if (m.NivelAcademicoId.HasValue) Campo("NivelAcademicoId", m.NivelAcademicoId.Value.ToString());
        Campo("Estado", m.Estado.ToString());
        Campo("Destacada", m.Destacada ? "true" : "false");
        if (m.CompaniaId.HasValue) Campo("CompaniaId", m.CompaniaId.Value.ToString());
        Campo("QuitarPortada", m.QuitarPortada ? "true" : "false");
        Campo("QuitarPdf", m.QuitarPdf ? "true" : "false");

        if (portada is not null)
        {
            var fc = new StreamContent(portada.OpenReadStream());
            fc.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(portada.ContentType) ? "application/octet-stream" : portada.ContentType);
            c.Add(fc, "Portada", portada.FileName);
        }
        if (pdf is not null)
        {
            var fc = new StreamContent(pdf.OpenReadStream());
            fc.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            c.Add(fc, "Pdf", pdf.FileName);
        }
        return c;
    }

    private static async Task<PublicacionResultado> MapearResultadoAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return new PublicacionResultado(EstadoPublicacionApi.Ok);
        return resp.StatusCode switch
        {
            HttpStatusCode.NotFound => new PublicacionResultado(EstadoPublicacionApi.NoEncontrado),
            HttpStatusCode.Forbidden => new PublicacionResultado(EstadoPublicacionApi.Prohibido),
            _ => new PublicacionResultado(EstadoPublicacionApi.Error, await LeerErrorAsync(resp, ct))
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
