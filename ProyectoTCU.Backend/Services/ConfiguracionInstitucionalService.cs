using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Backend.Services;

/// <summary>Claves estables de configuración institucional (solo las realmente usadas).</summary>
public static class ClavesConfiguracion
{
    public const string LogoSvg = "Identidad.LogoSvg";
    public const string ColorPrimario = "Tema.ColorPrimario";
    public const string ColorSecundario = "Tema.ColorSecundario";
}

/// <summary>Valores por defecto de marca (cuando no hay configuración cargada).</summary>
public static class TemaPorDefecto
{
    public const string Nombre = "El Niño y la Bola";
    public const string ColorPrimario = "#2C74B3";
    public const string ColorSecundario = "#5BA82E";
}

/// <summary>Tema institucional resuelto (con valores por defecto) para inyectar en las vistas.</summary>
public record TemaInstitucional(
    string Nombre,
    string ColorPrimario,
    string ColorSecundario,
    string ColorPrimarioRgb,
    string ColorSecundarioRgb);

public interface IConfiguracionInstitucionalService
{
    /// <summary>Todas las configuraciones, ordenadas por grupo y orden (para el panel).</summary>
    Task<IReadOnlyList<ConfiguracionInstitucional>> ListarAsync(CancellationToken ct = default);

    Task<ConfiguracionInstitucional?> ObtenerAsync(string clave, CancellationToken ct = default);

    Task<string?> ObtenerValorAsync(string clave, CancellationToken ct = default);

    /// <summary>Tema (nombre + colores) ya resuelto con valores por defecto.</summary>
    Task<TemaInstitucional> ObtenerTemaAsync(CancellationToken ct = default);

    /// <summary>Markup &lt;symbol id="logo"…&gt; a partir del SVG cargado, o null si no hay (usar default).</summary>
    Task<string?> ObtenerLogoSymbolAsync(CancellationToken ct = default);

    /// <summary>Crea/actualiza el valor de una clave. Registra usuario y fecha.</summary>
    Task ActualizarValorAsync(string clave, string? valor, string? usuarioId, CancellationToken ct = default);

    /// <summary>Valida que sea SVG, lo sanea y lo guarda como logo. Devuelve mensaje de error o null.</summary>
    Task<string?> GuardarLogoAsync(Stream contenido, string? usuarioId, CancellationToken ct = default);
}

public class ConfiguracionInstitucionalService : IConfiguracionInstitucionalService
{
    private const string CacheKey = "config_institucional_dict";
    private const long MaxLogoBytes = 512 * 1024; // 512 KB

    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public ConfiguracionInstitucionalService(ApplicationDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IReadOnlyList<ConfiguracionInstitucional>> ListarAsync(CancellationToken ct = default) =>
        await _db.ConfiguracionesInstitucionales
            .Include(c => c.ActualizadoPor)
            .AsNoTracking()
            .OrderBy(c => c.Grupo).ThenBy(c => c.Orden).ThenBy(c => c.Etiqueta)
            .ToListAsync(ct);

    public Task<ConfiguracionInstitucional?> ObtenerAsync(string clave, CancellationToken ct = default) =>
        _db.ConfiguracionesInstitucionales
            .Include(c => c.ActualizadoPor)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Clave == clave, ct);

    public async Task<string?> ObtenerValorAsync(string clave, CancellationToken ct = default)
    {
        var dict = await ObtenerDiccionarioAsync(ct);
        return dict.TryGetValue(clave, out var v) ? v : null;
    }

    public async Task<TemaInstitucional> ObtenerTemaAsync(CancellationToken ct = default)
    {
        var dict = await ObtenerDiccionarioAsync(ct);

        string Valor(string clave, string fallback) =>
            dict.TryGetValue(clave, out var v) && !string.IsNullOrWhiteSpace(v) ? v! : fallback;

        var primario = Valor(ClavesConfiguracion.ColorPrimario, TemaPorDefecto.ColorPrimario);
        var secundario = Valor(ClavesConfiguracion.ColorSecundario, TemaPorDefecto.ColorSecundario);

        // El nombre institucional es fijo (constante): ya no es una configuración editable.
        return new TemaInstitucional(
            TemaPorDefecto.Nombre,
            primario, secundario,
            HexARgb(primario, "44,116,179"),
            HexARgb(secundario, "91,168,46"));
    }

    public async Task<string?> ObtenerLogoSymbolAsync(CancellationToken ct = default)
    {
        var svg = await ObtenerValorAsync(ClavesConfiguracion.LogoSvg, ct);
        if (string.IsNullOrWhiteSpace(svg)) return null;

        // viewBox del SVG cargado (o derivado de width/height; si no hay, se omite).
        var viewBox = Regex.Match(svg, @"viewBox\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase).Groups[1].Value;
        if (string.IsNullOrWhiteSpace(viewBox))
        {
            var w = Regex.Match(svg, @"\bwidth\s*=\s*[""']?([\d.]+)", RegexOptions.IgnoreCase).Groups[1].Value;
            var h = Regex.Match(svg, @"\bheight\s*=\s*[""']?([\d.]+)", RegexOptions.IgnoreCase).Groups[1].Value;
            if (!string.IsNullOrWhiteSpace(w) && !string.IsNullOrWhiteSpace(h)) viewBox = $"0 0 {w} {h}";
        }

        // Contenido interno del <svg>…</svg>.
        var inner = Regex.Match(svg, @"<svg[^>]*>(.*)</svg>", RegexOptions.IgnoreCase | RegexOptions.Singleline).Groups[1].Value;
        if (string.IsNullOrWhiteSpace(inner)) return null;

        var vbAttr = string.IsNullOrWhiteSpace(viewBox) ? "" : $@" viewBox=""{viewBox}""";
        return $@"<symbol id=""logo""{vbAttr}>{inner}</symbol>";
    }

    public async Task ActualizarValorAsync(string clave, string? valor, string? usuarioId, CancellationToken ct = default)
    {
        var config = await _db.ConfiguracionesInstitucionales.FirstOrDefaultAsync(c => c.Clave == clave, ct);
        if (config is null)
        {
            config = new ConfiguracionInstitucional
            {
                Clave = clave,
                Grupo = "General",
                Etiqueta = clave
            };
            _db.ConfiguracionesInstitucionales.Add(config);
        }

        config.Valor = valor;
        config.FechaActualizacion = DateTime.UtcNow;
        config.ActualizadoPorId = usuarioId;

        await _db.SaveChangesAsync(ct);
        _cache.Remove(CacheKey);
    }

    public async Task<string?> GuardarLogoAsync(Stream contenido, string? usuarioId, CancellationToken ct = default)
    {
        using var reader = new StreamReader(contenido);
        var texto = (await reader.ReadToEndAsync(ct)).Trim();

        if (texto.Length == 0) return "El archivo está vacío.";
        if (texto.Length > MaxLogoBytes) return "El SVG es demasiado grande (máx. 512 KB).";

        // Validación de formato: debe ser un documento SVG real.
        if (!Regex.IsMatch(texto, @"<svg[\s>]", RegexOptions.IgnoreCase) ||
            !texto.Contains("</svg>", StringComparison.OrdinalIgnoreCase))
        {
            return "El archivo no es un SVG válido.";
        }

        // Saneamiento básico (defensa ante XSS al inyectar el SVG en línea):
        // se eliminan <script>, manejadores on* y URIs javascript:.
        texto = Regex.Replace(texto, @"<script[\s\S]*?</script>", "", RegexOptions.IgnoreCase);
        texto = Regex.Replace(texto, @"\son\w+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", "", RegexOptions.IgnoreCase);
        texto = Regex.Replace(texto, @"javascript:", "", RegexOptions.IgnoreCase);

        await ActualizarValorAsync(ClavesConfiguracion.LogoSvg, texto, usuarioId, ct);
        return null;
    }

    // --- internos ---

    private async Task<IReadOnlyDictionary<string, string?>> ObtenerDiccionarioAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, string?>? cached) && cached is not null)
        {
            return cached;
        }

        var dict = await _db.ConfiguracionesInstitucionales
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Clave, c => c.Valor, ct);

        _cache.Set(CacheKey, (IReadOnlyDictionary<string, string?>)dict, TimeSpan.FromMinutes(30));
        return dict;
    }

    private static string HexARgb(string hex, string fallback)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => $"{c}{c}"));
        if (hex.Length != 6 || !int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out _))
        {
            return fallback;
        }
        var r = Convert.ToInt32(hex.Substring(0, 2), 16);
        var g = Convert.ToInt32(hex.Substring(2, 2), 16);
        var b = Convert.ToInt32(hex.Substring(4, 2), 16);
        return $"{r},{g},{b}";
    }

    /// <summary>
    /// Claves predeterminadas (las siembra el DbSeeder). Solo las realmente usadas hoy:
    /// el logo y los dos colores institucionales.
    /// </summary>
    public static readonly ConfiguracionInstitucional[] Predeterminados =
    {
        new() { Clave = ClavesConfiguracion.LogoSvg, Tipo = TipoConfiguracion.Svg, Grupo = "Identidad", Etiqueta = "Logo institucional (SVG)", Orden = 1, Descripcion = "Logotipo oficial en formato SVG. Se aplica en todo el sistema." },
        new() { Clave = ClavesConfiguracion.ColorPrimario, Tipo = TipoConfiguracion.Color, Grupo = "Colores", Etiqueta = "Color principal", Orden = 1, Valor = TemaPorDefecto.ColorPrimario },
        new() { Clave = ClavesConfiguracion.ColorSecundario, Tipo = TipoConfiguracion.Color, Grupo = "Colores", Etiqueta = "Color secundario", Orden = 2, Valor = TemaPorDefecto.ColorSecundario }
    };
}
