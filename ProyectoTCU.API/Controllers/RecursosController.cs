using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Recursos (Fase 5 — primer módulo "pesado"). Reutiliza `IRecursoService`
/// (metadatos + archivo vía `IAlmacenArchivos`, configurado para apuntar a la MISMA carpeta
/// `App_Data/recursos` del MVC). Autorización por JWT: roles Admin/Coordinador/Tutor
/// (= policy PanelGestion) + verificación resource-based equivalente a `ManejadorAccesoCompania`
/// (Tutor por `SubidoPorId`, Coordinador por compañía). El binario llega como multipart; la
/// descarga pública sigue en el MVC (lee el disco compartido).
/// </summary>
[ApiController]
[Route("api/recursos")]
[Authorize(Roles = "Administrador,Coordinador,Tutor")]
public class RecursosController : ControllerBase
{
    private readonly IRecursoService _recursos;
    private readonly IUsuarioActual _usuarioActual;

    public RecursosController(IRecursoService recursos, IUsuarioActual usuarioActual)
    {
        _recursos = recursos;
        _usuarioActual = usuarioActual;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RecursoDto>>> Listar(CancellationToken ct)
    {
        var (companiaIds, subidoPorId) = Alcance();
        // El Admin ve también los recursos en la papelera; Coordinador/Tutor solo los activos.
        var incluirInactivos = _usuarioActual.EsAdministrador;
        var datos = await _recursos.ListarGestionAsync(companiaIds, subidoPorId, incluirInactivos, ct);
        return Ok(datos.Select(Map));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RecursoDto>> Obtener(int id, CancellationToken ct)
    {
        var recurso = await _recursos.ObtenerAsync(id, ct);
        if (recurso is null) return NotFound();
        if (!Autorizado(recurso)) return Forbid();
        return Ok(Map(recurso));
    }

    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Crear([FromForm] RecursoFormApi form, CancellationToken ct)
    {
        // Un no-admin solo puede subir recursos a sus compañías (equivale a AccesoCompania sobre int).
        if (form.CompaniaId is int cid && !PuedeUsarCompania(cid))
        {
            return BadRequest(new { error = "No puedes subir recursos a una compañía que no tienes asignada." });
        }
        if (form.Archivo is null)
        {
            return BadRequest(new { error = "Selecciona el archivo PDF." });
        }

        await using var contenido = form.Archivo.OpenReadStream();
        var (_, error) = await _recursos.SubirAsync(new RecursoInput
        {
            Nombre = form.Nombre,
            CompaniaId = form.CompaniaId,
            CategoriaId = form.CategoriaId,
            NivelAcademicoId = form.NivelAcademicoId,
            PublicacionId = form.PublicacionId,
            Contenido = contenido,
            NombreOriginal = form.Archivo.FileName,
            ContentType = form.Archivo.ContentType,
            TamanoBytes = form.Archivo.Length
        }, _usuarioActual.UsuarioId, ct);

        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPut("{id:int}")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Actualizar(int id, [FromForm] RecursoFormApi form, CancellationToken ct)
    {
        var existente = await _recursos.ObtenerAsync(id, ct);
        if (existente is null) return NotFound();
        if (!Autorizado(existente)) return Forbid();

        var input = new RecursoUpdateInput
        {
            Nombre = form.Nombre,
            CompaniaId = form.CompaniaId,
            CategoriaId = form.CategoriaId,
            NivelAcademicoId = form.NivelAcademicoId,
            PublicacionId = form.PublicacionId
        };

        // Reemplazo opcional del PDF.
        Stream? contenido = form.Archivo?.OpenReadStream();
        try
        {
            if (contenido is not null)
            {
                input.Contenido = contenido;
                input.NombreOriginal = form.Archivo!.FileName;
                input.TamanoBytes = form.Archivo.Length;
            }

            var error = await _recursos.ActualizarAsync(id, input, ct);
            return error is null ? Ok() : BadRequest(new { error });
        }
        finally
        {
            if (contenido is not null) await contenido.DisposeAsync();
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var recurso = await _recursos.ObtenerAsync(id, ct);
        if (recurso is null) return NotFound();
        if (!Autorizado(recurso)) return Forbid();

        // Borrado lógico (papelera): desaparece del panel de Tutor/Coordinador.
        var error = await _recursos.EliminarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    /// <summary>Restaura un recurso de la papelera (solo Admin).</summary>
    [HttpPost("{id:int}/restaurar")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Restaurar(int id, CancellationToken ct)
    {
        var error = await _recursos.RestaurarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    /// <summary>Eliminación física definitiva (solo Admin).</summary>
    [HttpDelete("{id:int}/definitivo")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> EliminarDefinitivo(int id, CancellationToken ct)
    {
        var error = await _recursos.EliminarDefinitivoAsync(id, ct);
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

    // Réplica de ManejadorAccesoCompania para un Recurso: Admin siempre; el resto exige la
    // compañía ACTUAL del recurso; el Tutor puro además debe ser quien lo subió.
    private bool Autorizado(Recurso r)
    {
        if (_usuarioActual.EsAdministrador) return true;
        if (r.CompaniaId is not int cid || !_usuarioActual.CompaniaIds.Contains(cid)) return false;
        if (_usuarioActual.EsCoordinador) return true;
        return r.SubidoPorId is not null && r.SubidoPorId == _usuarioActual.UsuarioId;
    }

    private bool PuedeUsarCompania(int companiaId) =>
        _usuarioActual.EsAdministrador || _usuarioActual.CompaniaIds.Contains(companiaId);

    private static RecursoDto Map(Recurso r) => new()
    {
        Id = r.Id,
        Nombre = r.Nombre,
        NombreArchivo = r.NombreArchivo,
        CompaniaId = r.CompaniaId,
        CompaniaNombre = r.Compania?.Nombre,
        CategoriaId = r.CategoriaId,
        NivelAcademicoId = r.NivelAcademicoId,
        PublicacionId = r.PublicacionId,
        PublicacionTitulo = r.Publicacion?.Titulo,
        TamanoBytes = r.TamanoBytes,
        Eliminado = !r.Activo,
        FechaEliminacion = r.FechaEliminacion,
        EliminadoPorNombre = r.EliminadoPor?.NombreCompleto
    };
}

/// <summary>Form multipart que recibe la API para crear/actualizar un recurso (metadatos + archivo).</summary>
public class RecursoFormApi
{
    public string Nombre { get; set; } = string.Empty;
    public int? CompaniaId { get; set; }
    public int? CategoriaId { get; set; }
    public int? NivelAcademicoId { get; set; }
    public int? PublicacionId { get; set; }
    public IFormFile? Archivo { get; set; }
}
