using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Configuración Institucional (solo Administrador). Centraliza ajustes generales
/// del sistema: hoy administra el logo SVG y los colores institucionales. La estructura
/// clave-valor permite agregar nuevas configuraciones a futuro sin cambiar el esquema.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class ConfiguracionController : Controller
{
    private readonly IConfiguracionInstitucionalService _config;
    private readonly IUsuarioActual _usuarioActual;

    public ConfiguracionController(IConfiguracionInstitucionalService config, IUsuarioActual usuarioActual)
    {
        _config = config;
        _usuarioActual = usuarioActual;
    }

    public async Task<IActionResult> Index()
    {
        var todas = await _config.ListarAsync();
        var logo = await _config.ObtenerAsync(ClavesConfiguracion.LogoSvg);
        var tema = await _config.ObtenerTemaAsync();

        var vm = new ConfiguracionIndexViewModel
        {
            Todas = todas,
            TieneLogo = !string.IsNullOrWhiteSpace(logo?.Valor),
            LogoFecha = logo?.FechaActualizacion,
            LogoUsuario = logo?.ActualizadoPor?.NombreCompleto,
            ColorPrimario = tema.ColorPrimario,
            ColorSecundario = tema.ColorSecundario
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(1 * 1024 * 1024)]
    public async Task<IActionResult> SubirLogo(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            TempData["Error"] = "Selecciona un archivo SVG.";
            return RedirectToAction(nameof(Index));
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (extension != ".svg")
        {
            TempData["Error"] = "El archivo debe ser un SVG (.svg).";
            return RedirectToAction(nameof(Index));
        }

        await using var contenido = archivo.OpenReadStream();
        var error = await _config.GuardarLogoAsync(contenido, _usuarioActual.UsuarioId);

        TempData[error is null ? "Exito" : "Error"] =
            error ?? "Logo actualizado. Ya se aplica en todo el sistema.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarColores(string colorPrimario, string colorSecundario)
    {
        if (!EsColorHex(colorPrimario) || !EsColorHex(colorSecundario))
        {
            TempData["Error"] = "Los colores deben tener formato hexadecimal (#RRGGBB).";
            return RedirectToAction(nameof(Index));
        }

        await _config.ActualizarValorAsync(ClavesConfiguracion.ColorPrimario, colorPrimario, _usuarioActual.UsuarioId);
        await _config.ActualizarValorAsync(ClavesConfiguracion.ColorSecundario, colorSecundario, _usuarioActual.UsuarioId);

        TempData["Exito"] = "Colores institucionales actualizados.";
        return RedirectToAction(nameof(Index));
    }

    private static bool EsColorHex(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && Regex.IsMatch(valor, "^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$");
}
