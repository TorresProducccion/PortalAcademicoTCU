using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Services.Correo;

namespace ProyectoTCU.Backend.Services;

public interface IFlujoEditorialService
{
    /// <summary>Borrador/Rechazado → Pendiente. Devuelve mensaje de error o null.</summary>
    Task<string?> EnviarAAprobacionAsync(int publicacionId, CancellationToken ct = default);

    /// <summary>Pendiente → Publicado. Notifica por correo al tutor autor.</summary>
    Task<string?> AprobarAsync(int publicacionId, string? urlDetalle, CancellationToken ct = default);

    /// <summary>Pendiente → Rechazado (motivo obligatorio). Notifica por correo al tutor autor.</summary>
    Task<string?> RechazarAsync(int publicacionId, string motivo, string? urlDetalle, CancellationToken ct = default);

    /// <summary>Pendientes de aprobación (filtradas por compañías si no es null).</summary>
    Task<IReadOnlyList<Publicacion>> ListarPendientesAsync(IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default);

    Task<int> ContarPendientesAsync(IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default);

    Task<IReadOnlyList<RevisionPublicacion>> ObtenerHistorialAsync(int publicacionId, CancellationToken ct = default);
}

public class FlujoEditorialService : IFlujoEditorialService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditoriaService _auditoria;
    private readonly IServicioCorreo _correo;
    private readonly IUsuarioActual _usuarioActual;
    private readonly ILogger<FlujoEditorialService> _logger;

    public FlujoEditorialService(
        ApplicationDbContext db,
        IAuditoriaService auditoria,
        IServicioCorreo correo,
        IUsuarioActual usuarioActual,
        ILogger<FlujoEditorialService> logger)
    {
        _db = db;
        _auditoria = auditoria;
        _correo = correo;
        _usuarioActual = usuarioActual;
        _logger = logger;
    }

    public async Task<string?> EnviarAAprobacionAsync(int publicacionId, CancellationToken ct = default)
    {
        var publicacion = await _db.Publicaciones.FirstOrDefaultAsync(p => p.Id == publicacionId, ct);
        if (publicacion is null) return "La publicación no existe.";

        if (publicacion.Estado is not (EstadoPublicacion.Borrador or EstadoPublicacion.Rechazado))
        {
            return "Solo se pueden enviar a aprobación publicaciones en Borrador o Rechazadas.";
        }

        var anterior = publicacion.Estado;
        publicacion.Estado = EstadoPublicacion.Pendiente;
        RegistrarRevision(publicacion.Id, AccionRevision.Enviada, anterior, EstadoPublicacion.Pendiente, null);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("EnviarAprobacion", "Publicacion", publicacionId.ToString(),
            $"Se envió a aprobación la publicación «{publicacion.Titulo}».", ct);

        return null;
    }

    public async Task<string?> AprobarAsync(int publicacionId, string? urlDetalle, CancellationToken ct = default)
    {
        var publicacion = await _db.Publicaciones
            .Include(p => p.Autor)
            .FirstOrDefaultAsync(p => p.Id == publicacionId, ct);
        if (publicacion is null) return "La publicación no existe.";

        if (publicacion.Estado != EstadoPublicacion.Pendiente)
        {
            return "Solo se pueden aprobar publicaciones pendientes.";
        }

        publicacion.Estado = EstadoPublicacion.Publicado;
        publicacion.FechaPublicacion ??= DateTime.UtcNow;
        RegistrarRevision(publicacion.Id, AccionRevision.Aprobada, EstadoPublicacion.Pendiente, EstadoPublicacion.Publicado, null);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Aprobar", "Publicacion", publicacionId.ToString(),
            $"Se aprobó la publicación «{publicacion.Titulo}».", ct);

        await NotificarAutorAsync(publicacion, aprobada: true, motivo: null, urlDetalle, ct);
        return null;
    }

    public async Task<string?> RechazarAsync(int publicacionId, string motivo, string? urlDetalle, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return "Debes indicar el motivo del rechazo.";
        }

        var publicacion = await _db.Publicaciones
            .Include(p => p.Autor)
            .FirstOrDefaultAsync(p => p.Id == publicacionId, ct);
        if (publicacion is null) return "La publicación no existe.";

        if (publicacion.Estado != EstadoPublicacion.Pendiente)
        {
            return "Solo se pueden rechazar publicaciones pendientes.";
        }

        publicacion.Estado = EstadoPublicacion.Rechazado;
        RegistrarRevision(publicacion.Id, AccionRevision.Rechazada, EstadoPublicacion.Pendiente, EstadoPublicacion.Rechazado, motivo.Trim());
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Rechazar", "Publicacion", publicacionId.ToString(),
            $"Se rechazó la publicación «{publicacion.Titulo}». Motivo: {motivo.Trim()}", ct);

        await NotificarAutorAsync(publicacion, aprobada: false, motivo.Trim(), urlDetalle, ct);
        return null;
    }

    public async Task<IReadOnlyList<Publicacion>> ListarPendientesAsync(
        IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default)
    {
        var query = _db.Publicaciones
            .Include(p => p.Autor)
            .Include(p => p.Compania)
            .Include(p => p.Nivel)
            .AsNoTracking()
            .Where(p => p.Estado == EstadoPublicacion.Pendiente);

        if (companiaIds is not null)
        {
            query = query.Where(p => p.CompaniaId != null && companiaIds.Contains(p.CompaniaId.Value));
        }

        return await query.OrderBy(p => p.FechaCreacion).ToListAsync(ct);
    }

    public Task<int> ContarPendientesAsync(IReadOnlyCollection<int>? companiaIds, CancellationToken ct = default)
    {
        var query = _db.Publicaciones.Where(p => p.Estado == EstadoPublicacion.Pendiente);
        if (companiaIds is not null)
        {
            query = query.Where(p => p.CompaniaId != null && companiaIds.Contains(p.CompaniaId.Value));
        }
        return query.CountAsync(ct);
    }

    public async Task<IReadOnlyList<RevisionPublicacion>> ObtenerHistorialAsync(
        int publicacionId, CancellationToken ct = default) =>
        await _db.RevisionesPublicacion
            .Include(r => r.Revisor)
            .AsNoTracking()
            .Where(r => r.PublicacionId == publicacionId)
            .OrderByDescending(r => r.Fecha)
            .ToListAsync(ct);

    private void RegistrarRevision(
        int publicacionId, AccionRevision accion,
        EstadoPublicacion anterior, EstadoPublicacion nuevo, string? motivo)
    {
        _db.RevisionesPublicacion.Add(new RevisionPublicacion
        {
            PublicacionId = publicacionId,
            RevisorId = _usuarioActual.UsuarioId,
            Accion = accion,
            EstadoAnterior = anterior,
            EstadoNuevo = nuevo,
            Motivo = motivo,
            Fecha = DateTime.UtcNow
        });
    }

    private async Task NotificarAutorAsync(
        Publicacion publicacion, bool aprobada, string? motivo, string? urlDetalle, CancellationToken ct)
    {
        var correoAutor = publicacion.Autor?.Email;
        if (string.IsNullOrWhiteSpace(correoAutor))
        {
            // Sin correo de autor (p. ej. AutorId nulo en registros legados): se deja traza.
            await _auditoria.RegistrarAsync("NotificarAutorOmitido", "Publicacion", publicacion.Id.ToString(),
                $"No se notificó la {(aprobada ? "aprobación" : "rechazo")} de «{publicacion.Titulo}»: el autor no tiene correo.", ct);
            return;
        }

        var accion = aprobada ? "aprobación" : "rechazo";

        // El correo es best-effort: la resolución (aprobar/rechazar) ya se guardó; un fallo
        // de envío (p. ej. token de Gmail caducado) NO debe tumbar la operación. El resultado
        // del envío se registra en el log (nivel Error) y en la auditoría (trazabilidad).
        try
        {

        var titulo = aprobada ? "Tu publicación fue aprobada" : "Tu publicación fue rechazada";
        var colorTitulo = aprobada ? "#5BA82E" : "#C9302C";
        var detalleMotivo = aprobada
            ? "<p>Ya está visible como <strong>Publicada</strong>.</p>"
            : $"<p><strong>Motivo del rechazo:</strong> {motivo}</p><p>Puedes corregirla y volver a enviarla a aprobación.</p>";
        var enlace = string.IsNullOrWhiteSpace(urlDetalle)
            ? ""
            : $"""<p style="text-align:center;margin:20px 0"><a href="{urlDetalle}" style="background:#2C74B3;color:#fff;padding:10px 22px;border-radius:50rem;text-decoration:none">Ver publicación</a></p>""";

        var cuerpo = $"""
            <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
              <h2 style="color:{colorTitulo};margin-top:0">{titulo}</h2>
              <p>Hola <strong>{publicacion.Autor!.NombreCompleto}</strong>:</p>
              <p>Tu publicación <strong>«{publicacion.Titulo}»</strong> fue revisada.</p>
              {detalleMotivo}
              {enlace}
            </div>
            """;

            await _correo.EnviarAsync(correoAutor, $"{titulo} — El Niño y la Bola", cuerpo, ct);

            await _auditoria.RegistrarAsync("NotificarAutor", "Publicacion", publicacion.Id.ToString(),
                $"Correo de {accion} enviado al autor ({correoAutor}) de «{publicacion.Titulo}».", ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Resolución registrada, pero no se pudo notificar por correo al autor ({Correo}) de la publicación {PublicacionId}.",
                correoAutor, publicacion.Id);

            await _auditoria.RegistrarAsync("NotificarAutorFallido", "Publicacion", publicacion.Id.ToString(),
                $"No se pudo enviar el correo de {accion} al autor ({correoAutor}) de «{publicacion.Titulo}»: {ex.Message}", ct);
        }
    }
}
