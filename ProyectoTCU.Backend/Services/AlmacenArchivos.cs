using Microsoft.Extensions.Options;

namespace ProyectoTCU.Backend.Services;

/// <summary>Configuración del almacenamiento de archivos (sección "Almacenamiento").</summary>
public class OpcionesAlmacenamiento
{
    public const string Seccion = "Almacenamiento";

    /// <summary>Ruta base ABSOLUTA (el Frontend la resuelve fuera del webroot).</summary>
    public string RutaBase { get; set; } = string.Empty;

    public int TamanoMaximoMB { get; set; } = 10;
}

public interface IAlmacenArchivos
{
    /// <summary>Guarda el contenido y devuelve el nombre físico generado (GUID.ext).</summary>
    Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct = default);

    Stream? Abrir(string nombreFisico);

    void Eliminar(string nombreFisico);
}

/// <summary>Almacenamiento en disco local, fuera del webroot (no servible por URL directa).</summary>
public class AlmacenArchivosLocal : IAlmacenArchivos
{
    private readonly OpcionesAlmacenamiento _opciones;

    public AlmacenArchivosLocal(IOptions<OpcionesAlmacenamiento> opciones) => _opciones = opciones.Value;

    public async Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_opciones.RutaBase);

        var nombreFisico = $"{Guid.NewGuid():N}{extension}";
        var ruta = Path.Combine(_opciones.RutaBase, nombreFisico);

        await using var destino = File.Create(ruta);
        await contenido.CopyToAsync(destino, ct);

        return nombreFisico;
    }

    public Stream? Abrir(string nombreFisico)
    {
        // Path.GetFileName evita salirse de la carpeta base (path traversal).
        var ruta = Path.Combine(_opciones.RutaBase, Path.GetFileName(nombreFisico));
        return File.Exists(ruta) ? File.OpenRead(ruta) : null;
    }

    public void Eliminar(string nombreFisico)
    {
        var ruta = Path.Combine(_opciones.RutaBase, Path.GetFileName(nombreFisico));
        if (File.Exists(ruta)) File.Delete(ruta);
    }
}
