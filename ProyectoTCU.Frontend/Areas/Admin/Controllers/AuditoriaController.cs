using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class AuditoriaController : Controller
{
    // Consume la API (Fase 9). La bitácora se carga completa y DataTables pagina/busca en el cliente.
    private readonly IAuditoriaApiService _auditoria;

    public AuditoriaController(IAuditoriaApiService auditoria) => _auditoria = auditoria;

    public async Task<IActionResult> Index()
    {
        var registros = await _auditoria.ListarAsync();
        var items = registros.Select(Map).ToList();

        var vm = new AuditoriaIndexViewModel
        {
            // Se reconstruye PagedResult (una sola página con todo) para no tocar vista/ViewModel.
            Resultado = new PagedResult<RegistroAuditoria>
            {
                Items = items,
                Total = items.Count,
                Page = 1,
                PageSize = items.Count == 0 ? 1 : items.Count
            }
        };
        return View(vm);
    }

    private static RegistroAuditoria Map(AuditoriaDto d) => new()
    {
        Id = d.Id,
        Fecha = d.Fecha,
        UsuarioNombre = d.UsuarioNombre,
        Accion = d.Accion,
        Entidad = d.Entidad,
        EntidadId = d.EntidadId,
        Detalle = d.Detalle,
        DireccionIp = d.DireccionIp
    };
}
