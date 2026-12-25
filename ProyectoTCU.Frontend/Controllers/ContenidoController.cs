using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Services;

namespace ProyectoTCU.Frontend.Controllers;

/// <summary>
/// Sirve los archivos (portada y PDF) de las publicaciones. Los archivos viven
/// fuera del webroot, por lo que SIEMPRE se entregan por este controlador.
/// Plataforma privada: requiere autenticación (FallbackPolicy). Las publicaciones
/// no publicadas solo son accesibles para los roles de gestión.
/// </summary>
[Authorize]
public class ContenidoController : Controller
{
    private readonly IPublicacionService _publicaciones;
    private readonly IAlmacenArchivos _almacen;

    public ContenidoController(IPublicacionService publicaciones, IAlmacenArchivos almacen)
    {
        _publicaciones = publicaciones;
        _almacen = almacen;
    }

    [HttpGet("contenido/portada/{id:int}")]
    public async Task<IActionResult> Portada(int id)
    {
        var pub = await _publicaciones.ObtenerAsync(id);
        if (pub?.PortadaArchivo is null || !PuedeVer(pub)) return NotFound();

        var stream = _almacen.Abrir(pub.PortadaArchivo);
        if (stream is null) return NotFound();

        return File(stream, ContentTypePorExtension(Path.GetExtension(pub.PortadaArchivo)));
    }

    [HttpGet("contenido/pdf/{id:int}")]
    public async Task<IActionResult> Pdf(int id)
    {
        var pub = await _publicaciones.ObtenerAsync(id);
        if (pub?.PdfArchivo is null || !PuedeVer(pub)) return NotFound();

        var stream = _almacen.Abrir(pub.PdfArchivo);
        if (stream is null) return NotFound();

        return File(stream, "application/pdf", pub.PdfNombreOriginal ?? "documento.pdf");
    }

    /// <summary>
    /// Publicadas: cualquier autenticado. No publicadas: Administrador/Coordinador, y el
    /// Tutor solo si es el autor (no puede ver archivos de borradores/pendientes ajenos).
    /// </summary>
    private bool PuedeVer(Publicacion pub)
    {
        if (pub.Estado == EstadoPublicacion.Publicado) return true;
        if (User.IsInRole("Administrador") || User.IsInRole("Coordinador")) return true;
        if (User.IsInRole("Tutor"))
            return pub.AutorId == User.FindFirstValue(ClaimTypes.NameIdentifier);
        return false;
    }

    private static string ContentTypePorExtension(string extension) => extension.ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "image/jpeg"
    };
}
