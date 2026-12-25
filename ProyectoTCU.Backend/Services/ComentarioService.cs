using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Services;

public interface IComentarioService
{
    Task<IReadOnlyList<Comentario>> ListarVisiblesAsync(int publicacionId, CancellationToken ct = default);

    /// <summary>Comenta una publicación PUBLICADA. Devuelve mensaje de error o null.</summary>
    Task<string?> CrearAsync(int publicacionId, string contenido, string usuarioId, CancellationToken ct = default);

    /// <summary>Comentarios (visibles y ocultos) para moderación, filtrados por compañías.</summary>
    Task<IReadOnlyList<Comentario>> ListarModeracionAsync(IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default);

    /// <summary>Total de comentarios registrados (para métricas del panel).</summary>
    Task<int> ContarAsync(CancellationToken ct = default);

    Task<Comentario?> ObtenerAsync(int id, CancellationToken ct = default);

    Task<string?> OcultarAsync(int id, CancellationToken ct = default);
    Task<string?> MostrarAsync(int id, CancellationToken ct = default);
}

public class ComentarioService : IComentarioService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditoriaService _auditoria;
    private readonly IUsuarioActual _usuarioActual;

    public ComentarioService(ApplicationDbContext db, IAuditoriaService auditoria, IUsuarioActual usuarioActual)
    {
        _db = db;
        _auditoria = auditoria;
        _usuarioActual = usuarioActual;
    }

    public async Task<IReadOnlyList<Comentario>> ListarVisiblesAsync(int publicacionId, CancellationToken ct = default) =>
        await _db.Comentarios
            .Include(c => c.Usuario)
            .AsNoTracking()
            .Where(c => c.PublicacionId == publicacionId && c.Estado == EstadoComentario.Visible)
            .OrderByDescending(c => c.FechaCreacion)
            .ToListAsync(ct);

    public async Task<string?> CrearAsync(int publicacionId, string contenido, string usuarioId, CancellationToken ct = default)
    {
        contenido = contenido.Trim();
        if (contenido.Length is < 3 or > 1000)
        {
            return "El comentario debe tener entre 3 y 1000 caracteres.";
        }

        var publicada = await _db.Publicaciones.AnyAsync(
            p => p.Id == publicacionId && p.Estado == EstadoPublicacion.Publicado, ct);
        if (!publicada)
        {
            return "Solo se pueden comentar publicaciones publicadas.";
        }

        _db.Comentarios.Add(new Comentario
        {
            PublicacionId = publicacionId,
            UsuarioId = usuarioId,
            Contenido = contenido
        });
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Comentar", "Comentario", publicacionId.ToString(),
            $"Nuevo comentario en la publicación {publicacionId}.", ct);
        return null;
    }

    public async Task<IReadOnlyList<Comentario>> ListarModeracionAsync(
        IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default)
    {
        var query = _db.Comentarios
            .Include(c => c.Usuario)
            .Include(c => c.Publicacion)
            .AsNoTracking()
            .AsQueryable();

        if (companiaIds is not null)
        {
            query = query.Where(c =>
                c.Publicacion!.CompaniaId != null && companiaIds.Contains(c.Publicacion.CompaniaId.Value));
        }

        return await query.OrderByDescending(c => c.FechaCreacion).ToListAsync(ct);
    }

    public Task<int> ContarAsync(CancellationToken ct = default) =>
        _db.Comentarios.CountAsync(ct);

    public Task<Comentario?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _db.Comentarios.Include(c => c.Publicacion).FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<string?> OcultarAsync(int id, CancellationToken ct = default) =>
        CambiarEstadoAsync(id, EstadoComentario.Oculto, "Ocultar", ct);

    public Task<string?> MostrarAsync(int id, CancellationToken ct = default) =>
        CambiarEstadoAsync(id, EstadoComentario.Visible, "Mostrar", ct);

    private async Task<string?> CambiarEstadoAsync(int id, EstadoComentario estado, string accion, CancellationToken ct)
    {
        var comentario = await _db.Comentarios.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (comentario is null) return "El comentario no existe.";

        comentario.Estado = estado;
        comentario.ModeradoPorId = _usuarioActual.UsuarioId;
        comentario.FechaModeracion = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync(accion, "Comentario", id.ToString(),
            $"Se moderó el comentario {id} ({estado}).", ct);
        return null;
    }
}
