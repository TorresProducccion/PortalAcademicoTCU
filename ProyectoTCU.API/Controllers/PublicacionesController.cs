using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Publicaciones (Fase 6 — el módulo central). Reutiliza `IPublicacionService`
/// (metadatos + portada/PDF vía `IAlmacenArchivos`, carpeta `App_Data/recursos` compartida
/// con el MVC + slug). Autorización por JWT: roles Admin/Coordinador/Tutor (= PanelGestion)
/// + verificación resource-based (réplica de `ManejadorAccesoCompania`: Admin siempre; Tutor
/// puro por `AutorId`; Coordinador por compañía). El AutorId se toma del JWT; los no-admin
/// no eligen estado (se fuerza Borrador al crear / se conserva al editar). Las portada/PDF
/// llegan como multipart; el servir de archivos y el flujo editorial siguen en el MVC.
/// </summary>
[ApiController]
[Route("api/publicaciones")]
[Authorize(Roles = "Administrador,Coordinador,Tutor")]
public class PublicacionesController : ControllerBase
{
    private readonly IPublicacionService _service;
    private readonly IFlujoEditorialService _flujo;
    private readonly IUsuarioActual _usuarioActual;

    public PublicacionesController(
        IPublicacionService service,
        IFlujoEditorialService flujo,
        IUsuarioActual usuarioActual)
    {
        _service = service;
        _flujo = flujo;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PublicacionDto>>> Listar(CancellationToken ct)
    {
        var (companiaIds, autorId) = Alcance();
        // El Admin ve también las publicaciones en la papelera (marcadas como Eliminada);
        // Coordinador/Tutor solo las activas (el filtro global oculta las eliminadas).
        var incluirEliminadas = _usuarioActual.EsAdministrador;
        // DataTables pagina/busca en el cliente: el MVC carga todo (respetando el alcance).
        var resultado = await _service.ListarAsync(null, null, companiaIds, autorId, 1, int.MaxValue, incluirEliminadas, ct);
        return Ok(resultado.Items.Select(Map));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PublicacionDto>> Obtener(int id, CancellationToken ct)
    {
        var pub = await _service.ObtenerAsync(id, ct);
        if (pub is null) return NotFound();
        if (!Autorizado(pub)) return Forbid();
        return Ok(Map(pub));
    }

    [HttpPost]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Crear([FromForm] PublicacionFormApi form, CancellationToken ct)
    {
        // Un no-admin solo puede asignar publicaciones a sus compañías.
        if (form.CompaniaId is int cid && !PuedeUsarCompania(cid))
        {
            return BadRequest(new { error = "No puedes asignar publicaciones a una compañía que no tienes asignada." });
        }

        var input = MapInput(form);
        input.AutorId = _usuarioActual.UsuarioId;
        // Los roles no administradores siempre crean en Borrador (flujo editorial).
        input.Estado = _usuarioActual.EsAdministrador ? (EstadoPublicacion)form.Estado : EstadoPublicacion.Borrador;

        await using var portada = form.Portada?.OpenReadStream();
        await using var pdf = form.Pdf?.OpenReadStream();
        AdjuntarArchivos(form, input, portada, pdf);

        var id = await _service.CrearAsync(input, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Actualizar(int id, [FromForm] PublicacionFormApi form, CancellationToken ct)
    {
        var existente = await _service.ObtenerAsync(id, ct);
        if (existente is null) return NotFound();
        if (!Autorizado(existente)) return Forbid();

        var input = MapInput(form);
        // No-admin: el estado se conserva (las transiciones pasan por el flujo editorial).
        input.Estado = _usuarioActual.EsAdministrador ? (EstadoPublicacion)form.Estado : existente.Estado;

        await using var portada = form.Portada?.OpenReadStream();
        await using var pdf = form.Pdf?.OpenReadStream();
        AdjuntarArchivos(form, input, portada, pdf);

        var ok = await _service.ActualizarAsync(id, input, ct);
        return ok ? Ok() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var pub = await _service.ObtenerAsync(id, ct);
        if (pub is null) return NotFound();
        if (!Autorizado(pub)) return Forbid();

        // Borrado lógico (papelera): Tutor/Coordinador la envían a la papelera; desaparece de su panel.
        await _service.EliminarAsync(id, ct);
        return Ok();
    }

    /// <summary>Restaura una publicación de la papelera (solo Admin).</summary>
    [HttpPost("{id:int}/restaurar")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Restaurar(int id, CancellationToken ct)
    {
        var ok = await _service.RestaurarAsync(id, ct);
        return ok ? Ok() : NotFound();
    }

    /// <summary>Eliminación física definitiva (solo Admin).</summary>
    [HttpDelete("{id:int}/definitivo")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> EliminarDefinitivo(int id, CancellationToken ct)
    {
        var ok = await _service.EliminarDefinitivoAsync(id, ct);
        return ok ? Ok() : NotFound();
    }

    /// <summary>Historial editorial de la publicación (para el detalle). Auth resource-based.</summary>
    [HttpGet("{id:int}/historial")]
    public async Task<ActionResult<IEnumerable<RevisionDto>>> Historial(int id, CancellationToken ct)
    {
        var pub = await _service.ObtenerAsync(id, ct);
        if (pub is null) return NotFound();
        if (!Autorizado(pub)) return Forbid();

        var historial = await _flujo.ObtenerHistorialAsync(id, ct);
        return Ok(historial.Select(r => new RevisionDto
        {
            Accion = (int)r.Accion,
            EstadoAnterior = (int)r.EstadoAnterior,
            EstadoNuevo = (int)r.EstadoNuevo,
            Motivo = r.Motivo,
            Fecha = r.Fecha,
            RevisorNombre = r.Revisor?.NombreCompleto
        }));
    }

    /// <summary>Envía la publicación a aprobación (Borrador/Rechazado → Pendiente). Auth resource-based.</summary>
    [HttpPost("{id:int}/enviar-aprobacion")]
    public async Task<IActionResult> EnviarAprobacion(int id, CancellationToken ct)
    {
        var pub = await _service.ObtenerAsync(id, ct);
        if (pub is null) return NotFound();
        if (!Autorizado(pub)) return Forbid();

        var error = await _flujo.EnviarAAprobacionAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    // Alcance del listado por rol: Admin todo; Coordinador sus compañías; Tutor lo propio
    // DENTRO de sus compañías actuales (acceso por compañía vigente, no histórico).
    private (IReadOnlyCollection<int>?, string?) Alcance()
    {
        if (_usuarioActual.EsAdministrador) return (null, null);
        if (_usuarioActual.EsCoordinador) return (_usuarioActual.CompaniaIds, null);
        return (_usuarioActual.CompaniaIds, _usuarioActual.UsuarioId);
    }

    // Réplica de ManejadorAccesoCompania para una Publicacion: Admin siempre; el resto exige
    // la compañía ACTUAL del contenido; el Tutor puro además debe ser el autor.
    private bool Autorizado(Publicacion p)
    {
        if (_usuarioActual.EsAdministrador) return true;
        if (p.CompaniaId is not int cid || !_usuarioActual.CompaniaIds.Contains(cid)) return false;
        if (_usuarioActual.EsCoordinador) return true;
        return p.AutorId is not null && p.AutorId == _usuarioActual.UsuarioId;
    }

    private bool PuedeUsarCompania(int companiaId) =>
        _usuarioActual.EsAdministrador || _usuarioActual.CompaniaIds.Contains(companiaId);

    private static void AdjuntarArchivos(PublicacionFormApi form, PublicacionInput input, Stream? portada, Stream? pdf)
    {
        if (portada is not null)
        {
            input.PortadaContenido = portada;
            input.PortadaExtension = Path.GetExtension(form.Portada!.FileName).ToLowerInvariant();
        }
        if (pdf is not null)
        {
            input.PdfContenido = pdf;
            input.PdfNombreOriginal = Path.GetFileName(form.Pdf!.FileName);
        }
    }

    private static PublicacionInput MapInput(PublicacionFormApi f) => new()
    {
        Titulo = f.Titulo,
        Resumen = f.Resumen,
        Contenido = f.Contenido,
        CategoriaId = f.CategoriaId,
        NivelAcademicoId = f.NivelAcademicoId,
        Destacada = f.Destacada,
        CompaniaId = f.CompaniaId,
        QuitarPortada = f.QuitarPortada,
        QuitarPdf = f.QuitarPdf
    };

    private static PublicacionDto Map(Publicacion p) => new()
    {
        Id = p.Id,
        Titulo = p.Titulo,
        Resumen = p.Resumen,
        Contenido = p.Contenido,
        Destacada = p.Destacada,
        Estado = (int)p.Estado,
        FechaCreacion = p.FechaCreacion,
        CompaniaId = p.CompaniaId,
        CompaniaNombre = p.Compania?.Nombre,
        CategoriaId = p.CategoriaId,
        CategoriaNombre = p.Categoria?.Nombre,
        CategoriaColor = p.Categoria?.Color,
        NivelAcademicoId = p.NivelAcademicoId,
        NivelNombre = p.Nivel?.Nombre,
        AutorNombre = p.Autor?.NombreCompleto,
        TienePortada = p.PortadaArchivo is not null,
        PdfNombreOriginal = p.PdfNombreOriginal,
        Eliminada = p.Eliminada,
        FechaEliminacion = p.FechaEliminacion,
        EliminadaPorNombre = p.EliminadaPor?.NombreCompleto
    };
}

/// <summary>Form multipart que recibe la API para crear/actualizar una publicación (metadatos + portada + PDF).</summary>
public class PublicacionFormApi
{
    public string Titulo { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string? Contenido { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int Estado { get; set; }
    public bool Destacada { get; set; }
    public int? CompaniaId { get; set; }
    public bool QuitarPortada { get; set; }
    public bool QuitarPdf { get; set; }
    public IFormFile? Portada { get; set; }
    public IFormFile? Pdf { get; set; }
}
