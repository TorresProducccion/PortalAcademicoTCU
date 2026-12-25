using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class DashboardController : Controller
{
    private const int RecientesMostradas = 5;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPublicacionService _publicaciones;
    private readonly IComentarioService _comentarios;

    public DashboardController(
        UserManager<ApplicationUser> userManager,
        IPublicacionService publicaciones,
        IComentarioService comentarios)
    {
        _userManager = userManager;
        _publicaciones = publicaciones;
        _comentarios = comentarios;
    }

    public async Task<IActionResult> Index()
    {
        // Últimas publicaciones (todas las compañías) y cola editorial pendiente.
        var recientes = await _publicaciones.ListarAsync(null, null, null, null, 1, RecientesMostradas);
        var pendientes = await _publicaciones.ListarAsync(
            null, EstadoPublicacion.Pendiente, null, null, 1, RecientesMostradas);

        var vm = new AdminDashboardViewModel
        {
            TotalUsuarios = await _userManager.Users.CountAsync(),
            TotalPublicaciones = await _publicaciones.ContarAsync(),
            // "Pendientes" = registros de Lector autoregistrados esperando aprobación del Admin.
            TotalPendientes = await _userManager.Users
                .CountAsync(u => u.Estado == EstadoCuenta.PendienteAprobacion),
            TotalComentarios = await _comentarios.ContarAsync(),
            TotalAprobacionesPendientes = pendientes.Total,
            PublicacionesRecientes = recientes.Items,
            AprobacionesPendientes = pendientes.Items
        };

        return View(vm);
    }

    // Marcador de posición para las secciones del menú aún no implementadas.
    public IActionResult EnConstruccion(string? seccion = null)
    {
        ViewData["Seccion"] = string.IsNullOrWhiteSpace(seccion) ? "Sección" : seccion;
        return View();
    }
}
