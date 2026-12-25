using System.Net;
using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Contracts.Responses;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>Resultado de crear/reenviar invitación: datos para el correo, o un error de negocio.</summary>
public sealed record ResultadoInvitacion(string? Token, string? Email, string? NombreCompleto, string? Error);

/// <summary>
/// Cliente HTTP del módulo Usuarios (consume `ProyectoTCU.API`). Devuelve DTOs de
/// `Contracts`. El correo de invitación lo envía el MVC con el token que retorna la API.
/// </summary>
public interface IUsuarioApiService
{
    Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default);
    Task<UsuarioDto?> ObtenerAsync(string id, CancellationToken ct = default);
    Task<ResultadoInvitacion> CrearAsync(UsuarioRequest req, CancellationToken ct = default);
    Task<string?> ActualizarAsync(string id, UsuarioRequest req, CancellationToken ct = default);
    Task<string?> DesactivarAsync(string id, CancellationToken ct = default);
    Task<string?> ReactivarAsync(string id, CancellationToken ct = default);
    Task<string?> AprobarAsync(string id, CancellationToken ct = default);
    Task<string?> RechazarAsync(string id, CancellationToken ct = default);
    Task<ResultadoInvitacion> ReenviarInvitacionAsync(string id, CancellationToken ct = default);
    Task<ResultadoInvitacion> EnviarRecuperacionAsync(string id, CancellationToken ct = default);
}

public class UsuarioApiService : IUsuarioApiService
{
    private readonly HttpClient _http;

    public UsuarioApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<UsuarioDto>>("api/usuarios", ct) ?? new List<UsuarioDto>();

    public async Task<UsuarioDto?> ObtenerAsync(string id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/usuarios/{id}", ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<UsuarioDto>(cancellationToken: ct);
    }

    public Task<ResultadoInvitacion> CrearAsync(UsuarioRequest req, CancellationToken ct = default) =>
        InterpretarInvitacionAsync(_http.PostAsJsonAsync("api/usuarios", req, ct), ct);

    public Task<string?> ActualizarAsync(string id, UsuarioRequest req, CancellationToken ct = default) =>
        InterpretarAsync(_http.PutAsJsonAsync($"api/usuarios/{id}", req, ct), ct);

    public Task<string?> DesactivarAsync(string id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/usuarios/{id}/desactivar", null, ct), ct);

    public Task<string?> ReactivarAsync(string id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/usuarios/{id}/reactivar", null, ct), ct);

    public Task<string?> AprobarAsync(string id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/usuarios/{id}/aprobar", null, ct), ct);

    public Task<string?> RechazarAsync(string id, CancellationToken ct = default) =>
        InterpretarAsync(_http.PostAsync($"api/usuarios/{id}/rechazar", null, ct), ct);

    public Task<ResultadoInvitacion> ReenviarInvitacionAsync(string id, CancellationToken ct = default) =>
        InterpretarInvitacionAsync(_http.PostAsync($"api/usuarios/{id}/reenviar-invitacion", null, ct), ct);

    public Task<ResultadoInvitacion> EnviarRecuperacionAsync(string id, CancellationToken ct = default) =>
        InterpretarInvitacionAsync(_http.PostAsync($"api/usuarios/{id}/enviar-recuperacion", null, ct), ct);

    /// <summary>Devuelve null si fue OK, o el mensaje de error de negocio que envía la API.</summary>
    private static async Task<string?> InterpretarAsync(Task<HttpResponseMessage> envio, CancellationToken ct)
    {
        var resp = await envio;
        return resp.IsSuccessStatusCode ? null : await LeerErrorAsync(resp, ct);
    }

    /// <summary>Para Crear/Reenviar: en éxito devuelve el token + datos del correo; si no, el error.</summary>
    private static async Task<ResultadoInvitacion> InterpretarInvitacionAsync(Task<HttpResponseMessage> envio, CancellationToken ct)
    {
        var resp = await envio;
        if (resp.IsSuccessStatusCode)
        {
            var datos = await resp.Content.ReadFromJsonAsync<InvitacionResponse>(cancellationToken: ct);
            return new ResultadoInvitacion(datos?.Token, datos?.Email, datos?.NombreCompleto, null);
        }
        return new ResultadoInvitacion(null, null, null, await LeerErrorAsync(resp, ct));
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
