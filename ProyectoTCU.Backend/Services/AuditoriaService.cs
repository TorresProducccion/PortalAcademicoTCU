using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

/// <summary>
/// Bitácora de negocio. Es de solo inserción y consulta, por lo que usa el
/// DbContext directamente (sin repositorio intermedio).
/// </summary>
public class AuditoriaService : IAuditoriaService
{
    private readonly ApplicationDbContext _db;
    private readonly IUsuarioActual _usuarioActual;

    public AuditoriaService(ApplicationDbContext db, IUsuarioActual usuarioActual)
    {
        _db = db;
        _usuarioActual = usuarioActual;
    }

    public async Task RegistrarAsync(string accion, string entidad, string? entidadId, string? detalle,
        CancellationToken ct = default)
    {
        _db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            Fecha = DateTime.UtcNow,
            UsuarioId = _usuarioActual.UsuarioId,
            UsuarioNombre = _usuarioActual.NombreUsuario,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId,
            Detalle = detalle,
            DireccionIp = _usuarioActual.DireccionIp
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<RegistroAuditoria>> ListarAsync(
        string? buscar, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;

        var query = _db.RegistrosAuditoria.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var term = buscar.Trim();
            query = query.Where(r =>
                (r.UsuarioNombre != null && r.UsuarioNombre.Contains(term)) ||
                r.Accion.Contains(term) ||
                r.Entidad.Contains(term) ||
                (r.Detalle != null && r.Detalle.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.Fecha)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<RegistroAuditoria>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
