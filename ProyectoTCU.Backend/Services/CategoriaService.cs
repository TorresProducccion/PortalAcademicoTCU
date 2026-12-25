using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Backend.Services;

public class CategoriaInput
{
    public string Nombre { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public string Color { get; set; } = "azul";
    public bool Activa { get; set; } = true;
}

public interface ICategoriaService
{
    Task<IReadOnlyList<(Categoria Categoria, int Publicaciones)>> ListarAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Categoria>> ListarActivasAsync(CancellationToken ct = default);
    Task<Categoria?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<string?> CrearAsync(CategoriaInput input, CancellationToken ct = default);
    Task<string?> ActualizarAsync(int id, CategoriaInput input, CancellationToken ct = default);

    /// <summary>Borrado lógico: marca la categoría como inactiva. Devuelve mensaje de error o null.</summary>
    Task<string?> DesactivarAsync(int id, CancellationToken ct = default);

    /// <summary>Reactiva una categoría inactiva. Devuelve mensaje de error o null.</summary>
    Task<string?> ReactivarAsync(int id, CancellationToken ct = default);
}

/// <summary>Catálogo simple: usa el DbContext directamente (mismo criterio que AuditoriaService).</summary>
public class CategoriaService : ICategoriaService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditoriaService _auditoria;

    public CategoriaService(ApplicationDbContext db, IAuditoriaService auditoria)
    {
        _db = db;
        _auditoria = auditoria;
    }

    public async Task<IReadOnlyList<(Categoria, int)>> ListarAsync(CancellationToken ct = default)
    {
        var datos = await _db.Categorias
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new { Categoria = c, Publicaciones = _db.Publicaciones.Count(p => p.CategoriaId == c.Id) })
            .ToListAsync(ct);

        return datos.Select(d => (d.Categoria, d.Publicaciones)).ToList();
    }

    public async Task<IReadOnlyList<Categoria>> ListarActivasAsync(CancellationToken ct = default) =>
        await _db.Categorias.AsNoTracking()
            .Where(c => c.Activa)
            .OrderBy(c => c.Nombre)
            .ToListAsync(ct);

    public Task<Categoria?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _db.Categorias.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<string?> CrearAsync(CategoriaInput input, CancellationToken ct = default)
    {
        var nombre = input.Nombre.Trim();
        if (await _db.Categorias.AnyAsync(c => c.Nombre == nombre, ct))
        {
            return $"Ya existe una categoría llamada «{nombre}».";
        }

        var categoria = new Categoria
        {
            Nombre = nombre,
            Icono = input.Icono?.Trim(),
            Color = input.Color,
            Activa = input.Activa
        };
        _db.Categorias.Add(categoria);
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Crear", "Categoria", categoria.Id.ToString(),
            $"Se creó la categoría «{nombre}».", ct);
        return null;
    }

    public async Task<string?> ActualizarAsync(int id, CategoriaInput input, CancellationToken ct = default)
    {
        var categoria = await ObtenerAsync(id, ct);
        if (categoria is null) return "La categoría no existe.";

        var nombre = input.Nombre.Trim();
        if (await _db.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != id, ct))
        {
            return $"Ya existe otra categoría llamada «{nombre}».";
        }

        categoria.Nombre = nombre;
        categoria.Icono = input.Icono?.Trim();
        categoria.Color = input.Color;
        categoria.Activa = input.Activa;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Actualizar", "Categoria", id.ToString(),
            $"Se actualizó la categoría «{nombre}».", ct);
        return null;
    }

    public async Task<string?> DesactivarAsync(int id, CancellationToken ct = default)
    {
        var categoria = await ObtenerAsync(id, ct);
        if (categoria is null) return "La categoría no existe.";
        if (!categoria.Activa) return "La categoría ya está inactiva.";

        categoria.Activa = false;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Desactivar", "Categoria", id.ToString(),
            $"Se desactivó la categoría «{categoria.Nombre}».", ct);
        return null;
    }

    public async Task<string?> ReactivarAsync(int id, CancellationToken ct = default)
    {
        var categoria = await ObtenerAsync(id, ct);
        if (categoria is null) return "La categoría no existe.";
        if (categoria.Activa) return "La categoría ya está activa.";

        categoria.Activa = true;
        await _db.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Reactivar", "Categoria", id.ToString(),
            $"Se reactivó la categoría «{categoria.Nombre}».", ct);
        return null;
    }
}
