using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Auditoría (Fase 9, último módulo del panel admin). Reutiliza
/// `IAuditoriaService` (solo lectura). Solo Administrador. Devuelve la bitácora
/// completa (más reciente primero); DataTables pagina y busca en el cliente.
/// El REGISTRO de eventos (`RegistrarAsync`) sigue ocurriendo dentro de los servicios
/// de dominio (MVC y API), no se expone por esta API.
/// </summary>
[ApiController]
[Route("api/auditoria")]
[Authorize(Roles = "Administrador")]
public class AuditoriaController : ControllerBase
{
    // La bitácora se carga completa: DataTables pagina/busca en el cliente.
    private const int TodosLosRegistros = int.MaxValue;

    private readonly IAuditoriaService _auditoria;

    public AuditoriaController(IAuditoriaService auditoria) => _auditoria = auditoria;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AuditoriaDto>>> Listar(CancellationToken ct)
    {
        var resultado = await _auditoria.ListarAsync(null, 1, TodosLosRegistros, ct);
        return Ok(resultado.Items.Select(Map));
    }

    private static AuditoriaDto Map(RegistroAuditoria r) => new()
    {
        Id = r.Id,
        Fecha = r.Fecha,
        UsuarioNombre = r.UsuarioNombre,
        Accion = r.Accion,
        Entidad = r.Entidad,
        EntidadId = r.EntidadId,
        Detalle = r.Detalle,
        DireccionIp = r.DireccionIp
    };
}
