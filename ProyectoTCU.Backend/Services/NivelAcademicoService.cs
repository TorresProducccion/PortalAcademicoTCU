using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

public class NivelAcademicoInput
{
    public int GrupoAcademicoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}

public interface INivelAcademicoService
{
    /// <summary>Grupos con sus niveles (para el listado agrupado y el mega-menú futuro).</summary>
    Task<IReadOnlyList<GrupoAcademico>> ListarGruposConNivelesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<NivelAcademico>> ListarActivosAsync(CancellationToken ct = default);
    Task<NivelAcademico?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(NivelAcademicoInput input, CancellationToken ct = default);
    Task<string?> ActualizarAsync(int id, NivelAcademicoInput input, CancellationToken ct = default);
    Task<string?> EliminarAsync(int id, CancellationToken ct = default);
}

/// <summary>Catálogo simple: usa el DbContext directamente (mismo criterio que AuditoriaService).</summary>
public class NivelAcademicoService : INivelAcademicoService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditoriaService _auditoria;

    public NivelAcademicoService(ApplicationDbContext db, IAuditoriaService auditoria)
    {
        _db = db;
        _auditoria = auditoria;
    }

    public async Task<IReadOnlyList<GrupoAcademico>> ListarGruposConNivelesAsync(CancellationToken ct = default) =>
        await _db.GruposAcademicos
            .AsNoTracking()
            .Include(g => g.Niveles.OrderBy(n => n.Orden))
            .OrderBy(g => g.Orden)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<NivelAcademico>> ListarActivosAsync(CancellationToken ct = default) =>
        await _db.NivelesAcademicos
            .AsNoTracking()
            .Include(n => n.Grupo)
            .Where(n => n.Activo)
            .OrderBy(n => n.Grupo!.Orden).ThenBy(n => n.Orden)
            .ToListAsync(ct);

    public Task<NivelAcademico?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _db.NivelesAcademicos.Include(n => n.Grupo).FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<string?> CrearAsync(NivelAcademicoInput input, CancellationToken ct = default)
    {
        var nombre = input.Nombre.Trim();
        if (await _db.NivelesAcademicos.AnyAsync(
                n => n.GrupoAcademicoId == input.GrupoAcademicoId && n.Nombre == nombre, ct))
        {
            return $"Ya existe el nivel «{nombre}» en ese grupo.";
        }

        var nivel = new NivelAcademico
        {
            GrupoAcademicoId = input.GrupoAcademicoId,
            Nombre = nombre,
            Orden = input.Orden,
            Activo = input.Activo
        };
        _db.NivelesAcademicos.Add(nivel);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Crear", "NivelAcademico", nivel.Id.ToString(),
            $"Se creó el nivel «{nombre}».", ct);
        return null;
    }

    public async Task<string?> ActualizarAsync(int id, NivelAcademicoInput input, CancellationToken ct = default)
    {
        var nivel = await _db.NivelesAcademicos.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (nivel is null) return "El nivel no existe.";

        var nombre = input.Nombre.Trim();
        if (await _db.NivelesAcademicos.AnyAsync(
                n => n.GrupoAcademicoId == input.GrupoAcademicoId && n.Nombre == nombre && n.Id != id, ct))
        {
            return $"Ya existe otro nivel «{nombre}» en ese grupo.";
        }

        nivel.GrupoAcademicoId = input.GrupoAcademicoId;
        nivel.Nombre = nombre;
        nivel.Orden = input.Orden;
        nivel.Activo = input.Activo;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Actualizar", "NivelAcademico", id.ToString(),
            $"Se actualizó el nivel «{nombre}».", ct);
        return null;
    }

    public async Task<string?> EliminarAsync(int id, CancellationToken ct = default)
    {
        var nivel = await _db.NivelesAcademicos.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (nivel is null) return "El nivel no existe.";

        if (await _db.Publicaciones.AnyAsync(p => p.NivelAcademicoId == id, ct))
        {
            return "No se puede eliminar: hay publicaciones que usan este nivel. Desactívalo en su lugar.";
        }

        _db.NivelesAcademicos.Remove(nivel);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Eliminar", "NivelAcademico", id.ToString(),
            $"Se eliminó el nivel «{nivel.Nombre}».", ct);
        return null;
    }
}
