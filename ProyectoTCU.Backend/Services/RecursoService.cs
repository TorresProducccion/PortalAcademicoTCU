using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

public class RecursoInput
{
    public string Nombre { get; set; } = string.Empty;
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int? CompaniaId { get; set; }
    public int? PublicacionId { get; set; }

    // Datos del archivo subido (el controlador los extrae del IFormFile).
    public Stream Contenido { get; set; } = Stream.Null;
    public string NombreOriginal { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
}

/// <summary>Datos para editar un recurso existente. El archivo es opcional (reemplazo).</summary>
public class RecursoUpdateInput
{
    public string Nombre { get; set; } = string.Empty;
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int? CompaniaId { get; set; }
    public int? PublicacionId { get; set; }

    // Reemplazo opcional del PDF. Si Contenido es null, se conserva el archivo actual.
    public Stream? Contenido { get; set; }
    public string? NombreOriginal { get; set; }
    public long TamanoBytes { get; set; }
}

public interface IRecursoService
{
    /// <param name="companiaIds">Si no es null, restringe a esas compañías (alcance del Coordinador).</param>
    /// <param name="subidoPorId">Si no es null, restringe a ese propietario (alcance del Tutor).</param>
    /// <param name="incluirInactivos">Si es true, incluye los recursos en la papelera (solo Admin).</param>
    Task<IReadOnlyList<Recurso>> ListarGestionAsync(
        IReadOnlyCollection<int>? companiaIds, string? subidoPorId, bool incluirInactivos = false, CancellationToken ct = default);

    /// <summary>Listado público: todos los recursos activos (los protegidos se muestran con candado).</summary>
    Task<IReadOnlyList<Recurso>> ListarPublicosAsync(int? categoriaId, CancellationToken ct = default);

    Task<IReadOnlyList<Recurso>> ListarPorPublicacionAsync(int publicacionId, CancellationToken ct = default);

    Task<Recurso?> ObtenerAsync(int id, CancellationToken ct = default);

    /// <summary>Valida (PDF real, tamaño) y guarda el recurso. Devuelve (id, error).</summary>
    Task<(int Id, string? Error)> SubirAsync(RecursoInput input, string? subidoPorId, CancellationToken ct = default);

    /// <summary>Actualiza los metadatos (y opcionalmente el PDF) de un recurso. Devuelve null si todo fue bien o el mensaje de error.</summary>
    Task<string?> ActualizarAsync(int id, RecursoUpdateInput input, CancellationToken ct = default);

    /// <summary>Borrado LÓGICO: envía el recurso a la papelera (conserva fila y archivo).</summary>
    Task<string?> EliminarAsync(int id, CancellationToken ct = default);

    /// <summary>Restaura un recurso de la papelera (solo Admin).</summary>
    Task<string?> RestaurarAsync(int id, CancellationToken ct = default);

    /// <summary>Eliminación FÍSICA definitiva (solo Admin): borra la fila y el archivo del disco.</summary>
    Task<string?> EliminarDefinitivoAsync(int id, CancellationToken ct = default);

    Task RegistrarDescargaAsync(Recurso recurso, string? usuarioId, string? ip, CancellationToken ct = default);
}

public class RecursoService : IRecursoService
{
    private readonly ApplicationDbContext _db;
    private readonly IAlmacenArchivos _almacen;
    private readonly IAuditoriaService _auditoria;
    private readonly IUsuarioActual _usuarioActual;
    private readonly Microsoft.Extensions.Options.IOptions<OpcionesAlmacenamiento> _opciones;

    public RecursoService(
        ApplicationDbContext db,
        IAlmacenArchivos almacen,
        IAuditoriaService auditoria,
        IUsuarioActual usuarioActual,
        Microsoft.Extensions.Options.IOptions<OpcionesAlmacenamiento> opciones)
    {
        _db = db;
        _almacen = almacen;
        _auditoria = auditoria;
        _usuarioActual = usuarioActual;
        _opciones = opciones;
    }

    private IQueryable<Recurso> Base() =>
        _db.Recursos
            .Include(r => r.Categoria)
            .Include(r => r.Nivel)
            .Include(r => r.Compania)
            .Include(r => r.Publicacion)
            .AsNoTracking();

    public async Task<IReadOnlyList<Recurso>> ListarGestionAsync(
        IReadOnlyCollection<int>? companiaIds, string? subidoPorId, bool incluirInactivos = false, CancellationToken ct = default)
    {
        var query = Base();
        // El Admin puede ver la papelera (recursos con borrado lógico) e incluye quién los eliminó.
        if (incluirInactivos) query = query.IgnoreQueryFilters().Include(r => r.EliminadoPor);
        if (companiaIds is not null)
        {
            query = query.Where(r => r.CompaniaId != null && companiaIds.Contains(r.CompaniaId.Value));
        }
        if (!string.IsNullOrEmpty(subidoPorId))
        {
            query = query.Where(r => r.SubidoPorId == subidoPorId);
        }
        return await query.OrderByDescending(r => r.FechaSubida).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Recurso>> ListarPublicosAsync(int? categoriaId, CancellationToken ct = default)
    {
        var query = Base().Where(r => r.Activo);
        if (categoriaId.HasValue) query = query.Where(r => r.CategoriaId == categoriaId.Value);
        return await query.OrderByDescending(r => r.FechaSubida).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Recurso>> ListarPorPublicacionAsync(int publicacionId, CancellationToken ct = default) =>
        await Base().Where(r => r.Activo && r.PublicacionId == publicacionId)
            .OrderBy(r => r.Nombre)
            .ToListAsync(ct);

    public Task<Recurso?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _db.Recursos.Include(r => r.Compania).FirstOrDefaultAsync(r => r.Id == id, ct);

    /// <summary>
    /// Valida tipo (.pdf), tamaño y firma binaria («%PDF-») del archivo. Devuelve
    /// null si es válido o el mensaje de error. Deja el stream en la posición 0.
    /// </summary>
    private async Task<string?> ValidarPdfAsync(Stream contenido, string nombreOriginal, long tamanoBytes, CancellationToken ct)
    {
        var extension = Path.GetExtension(nombreOriginal).ToLowerInvariant();
        if (extension != ".pdf")
        {
            return "Solo se permiten archivos PDF.";
        }

        var maximo = _opciones.Value.TamanoMaximoMB * 1024L * 1024L;
        if (tamanoBytes <= 0 || tamanoBytes > maximo)
        {
            return $"El archivo debe pesar entre 1 byte y {_opciones.Value.TamanoMaximoMB} MB.";
        }

        // Firma real del formato: un PDF inicia con "%PDF-".
        var firma = new byte[5];
        var leidos = await contenido.ReadAsync(firma.AsMemory(0, 5), ct);
        contenido.Position = 0;
        if (leidos < 5 || firma[0] != 0x25 || firma[1] != 0x50 || firma[2] != 0x44 || firma[3] != 0x46 || firma[4] != 0x2D)
        {
            return "El archivo no es un PDF válido.";
        }

        return null;
    }

    public async Task<(int Id, string? Error)> SubirAsync(
        RecursoInput input, string? subidoPorId, CancellationToken ct = default)
    {
        var errorArchivo = await ValidarPdfAsync(input.Contenido, input.NombreOriginal, input.TamanoBytes, ct);
        if (errorArchivo is not null)
        {
            return (0, errorArchivo);
        }

        var extension = Path.GetExtension(input.NombreOriginal).ToLowerInvariant();
        var nombreFisico = await _almacen.GuardarAsync(input.Contenido, extension, ct);

        var recurso = new Recurso
        {
            Nombre = input.Nombre.Trim(),
            NombreArchivo = Path.GetFileName(input.NombreOriginal),
            RutaArchivo = nombreFisico,
            TipoMime = "application/pdf",
            TamanoBytes = input.TamanoBytes,
            CategoriaId = input.CategoriaId,
            NivelAcademicoId = input.NivelAcademicoId,
            CompaniaId = input.CompaniaId,
            PublicacionId = input.PublicacionId,
            SubidoPorId = subidoPorId
        };
        _db.Recursos.Add(recurso);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Subir", "Recurso", recurso.Id.ToString(),
            $"Se subió el recurso «{recurso.Nombre}».", ct);

        return (recurso.Id, null);
    }

    public async Task<string?> ActualizarAsync(int id, RecursoUpdateInput input, CancellationToken ct = default)
    {
        var recurso = await _db.Recursos.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (recurso is null) return "El recurso no existe.";

        // Reemplazo opcional del archivo (mismas validaciones que al subir).
        if (input.Contenido is not null)
        {
            var errorArchivo = await ValidarPdfAsync(input.Contenido, input.NombreOriginal ?? "", input.TamanoBytes, ct);
            if (errorArchivo is not null) return errorArchivo;

            var extension = Path.GetExtension(input.NombreOriginal!).ToLowerInvariant();
            var anterior = recurso.RutaArchivo;
            recurso.RutaArchivo = await _almacen.GuardarAsync(input.Contenido, extension, ct);
            recurso.NombreArchivo = Path.GetFileName(input.NombreOriginal!);
            recurso.TamanoBytes = input.TamanoBytes;
            if (!string.IsNullOrEmpty(anterior)) _almacen.Eliminar(anterior);
        }

        recurso.Nombre = input.Nombre.Trim();
        recurso.CategoriaId = input.CategoriaId;
        recurso.NivelAcademicoId = input.NivelAcademicoId;
        // La compañía NO se modifica al editar: se conserva la de creación (historial).
        recurso.PublicacionId = input.PublicacionId;

        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Actualizar", "Recurso", recurso.Id.ToString(),
            $"Se actualizó el recurso «{recurso.Nombre}».", ct);

        return null;
    }

    public async Task<string?> EliminarAsync(int id, CancellationToken ct = default)
    {
        var recurso = await _db.Recursos.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (recurso is null) return "El recurso no existe.";

        // Borrado LÓGICO (papelera): se conservan la fila y el archivo. Desaparece del portal
        // y del panel de Tutor/Coordinador; el Admin lo ve para restaurar o eliminar definitivo.
        recurso.Activo = false;
        recurso.FechaEliminacion = DateTime.UtcNow;
        recurso.EliminadoPorId = _usuarioActual.UsuarioId;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Eliminar", "Recurso", id.ToString(),
            $"Se envió a la papelera el recurso «{recurso.Nombre}» (borrado lógico).", ct);
        return null;
    }

    public async Task<string?> RestaurarAsync(int id, CancellationToken ct = default)
    {
        var recurso = await _db.Recursos.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (recurso is null) return "El recurso no existe.";
        if (recurso.Activo) return "El recurso no está en la papelera.";

        recurso.Activo = true;
        recurso.FechaEliminacion = null;
        recurso.EliminadoPorId = null;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Restaurar", "Recurso", id.ToString(),
            $"Se restauró desde la papelera el recurso «{recurso.Nombre}».", ct);
        return null;
    }

    public async Task<string?> EliminarDefinitivoAsync(int id, CancellationToken ct = default)
    {
        var recurso = await _db.Recursos.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (recurso is null) return "El recurso no existe.";

        // Eliminación FÍSICA: aquí sí se borra la fila y el archivo del disco.
        _db.Recursos.Remove(recurso);
        await _db.SaveChangesAsync(ct);
        _almacen.Eliminar(recurso.RutaArchivo);

        await _auditoria.RegistrarAsync("EliminarDefinitivo", "Recurso", id.ToString(),
            $"Se eliminó definitivamente el recurso «{recurso.Nombre}».", ct);
        return null;
    }

    public async Task RegistrarDescargaAsync(Recurso recurso, string? usuarioId, string? ip, CancellationToken ct = default)
    {
        _db.Descargas.Add(new Descarga
        {
            RecursoId = recurso.Id,
            UsuarioId = usuarioId,
            DireccionIp = ip
        });
        await _db.SaveChangesAsync(ct);
    }
}
