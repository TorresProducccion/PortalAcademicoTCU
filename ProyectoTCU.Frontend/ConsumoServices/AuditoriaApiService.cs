using System.Net.Http.Json;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.Frontend.ConsumoServices;

/// <summary>
/// Cliente HTTP de la Auditoría (consume `ProyectoTCU.API`, Fase 9). Solo lectura:
/// trae la bitácora completa para el listado (DataTables pagina/busca en el cliente).
/// </summary>
public interface IAuditoriaApiService
{
    Task<IReadOnlyList<AuditoriaDto>> ListarAsync(CancellationToken ct = default);
}

public class AuditoriaApiService : IAuditoriaApiService
{
    private readonly HttpClient _http;

    public AuditoriaApiService(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<AuditoriaDto>> ListarAsync(CancellationToken ct = default) =>
        await _http.GetFromJsonAsync<List<AuditoriaDto>>("api/auditoria", ct) ?? new List<AuditoriaDto>();
}
