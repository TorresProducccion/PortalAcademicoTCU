namespace ProyectoTCU.Backend.Common;

/// <summary>
/// Resultado paginado genérico para los listados.
/// </summary>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Total { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(Total / (double)PageSize) : 0;
    public bool TienePrevia => Page > 1;
    public bool TieneSiguiente => Page < TotalPages;
}
