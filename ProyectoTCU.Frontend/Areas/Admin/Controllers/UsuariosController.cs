using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Frontend.ConsumoServices;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Areas.Admin.Controllers;

/// <summary>
/// Admin de Usuarios. MIGRADO (Fase 3): consume `ProyectoTCU.API` vía `IUsuarioApiService`
/// (BFF). El correo de INVITACIÓN se envía aquí porque el enlace de activación es una ruta
/// del MVC: la API devuelve el token y este controlador arma la URL y manda el correo. Los
/// desplegables de roles (Identity) y compañías (módulo no migrado) se arman localmente.
/// Las vistas y ViewModels NO cambian: se mapea el DTO de la API a los tipos que ya usaban.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Administrador")]
public class UsuariosController : Controller
{
    private readonly IUsuarioApiService _api;
    private readonly IInvitacionService _invitaciones;          // solo para enviar el correo (con la URL)
    private readonly ICompaniaService _companias;               // desplegable (módulo no migrado)
    private readonly RoleManager<ApplicationRole> _roleManager; // desplegable de roles (Identity)
    private readonly ILogger<UsuariosController> _logger;

    public UsuariosController(
        IUsuarioApiService api,
        IInvitacionService invitaciones,
        ICompaniaService companias,
        RoleManager<ApplicationRole> roleManager,
        ILogger<UsuariosController> logger)
    {
        _api = api;
        _invitaciones = invitaciones;
        _companias = companias;
        _roleManager = roleManager;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var usuarios = await _api.ListarAsync();
        // La vista espera PagedResult<UsuarioListadoDto> (con ApplicationUser); lo reconstruimos.
        var items = usuarios.Select(d => new UsuarioListadoDto
        {
            Usuario = new ApplicationUser
            {
                Id = d.Id,
                NombreCompleto = d.NombreCompleto,
                Email = d.Email,
                Estado = (EstadoCuenta)d.Estado
            },
            Rol = d.Rol,
            Companias = d.Companias
        }).ToList();

        var vm = new UsuarioIndexViewModel
        {
            Resultado = new PagedResult<UsuarioListadoDto>
            {
                Items = items,
                Total = items.Count,
                Page = 1,
                PageSize = items.Count == 0 ? 1 : items.Count
            }
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new UsuarioFormViewModel();
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UsuarioFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await CargarListasAsync(vm);
            return View(vm);
        }

        var resultado = await _api.CrearAsync(MapearRequest(vm));
        if (resultado.Error is not null || resultado.Token is null)
        {
            ModelState.AddModelError(string.Empty, resultado.Error ?? "No se pudo crear el usuario.");
            await CargarListasAsync(vm);
            return View(vm);
        }

        // El usuario YA quedó creado (lo crea la API). El correo es best-effort: si falla,
        // no se pierde el usuario; el admin puede reenviar la invitación.
        if (await EnviarInvitacionAsync(resultado))
        {
            TempData["Exito"] = $"Usuario creado. Se envió la invitación a {resultado.Email} (vence en {InvitacionService.DiasDeVigencia} días).";
        }
        else
        {
            TempData["Error"] = $"Usuario creado, pero NO se pudo enviar el correo de invitación a {resultado.Email} " +
                                "(servicio de correo no disponible). Usá «Reenviar invitación» desde el listado cuando se restablezca.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var usuario = await _api.ObtenerAsync(id);
        if (usuario is null) return NotFound();

        var vm = new UsuarioFormViewModel
        {
            Id = usuario.Id,
            NombreCompleto = usuario.NombreCompleto,
            Email = usuario.Email,
            Rol = usuario.Rol ?? "",
            CompaniaIds = usuario.CompaniaIds
        };
        await CargarListasAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UsuarioFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await CargarListasAsync(vm);
            return View(vm);
        }

        var error = await _api.ActualizarAsync(id, MapearRequest(vm));
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            await CargarListasAsync(vm);
            return View(vm);
        }

        TempData["Exito"] = "Usuario actualizado. Los cambios de rol o compañía aplican en su próximo inicio de sesión.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(string id)
    {
        var error = await _api.DesactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Usuario desactivado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(string id)
    {
        var error = await _api.ReactivarAsync(id);
        TempData[error is null ? "Exito" : "Error"] = error ?? "Usuario reactivado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(string id)
    {
        var error = await _api.AprobarAsync(id);
        // El resultado del correo (best-effort) queda en la auditoría; no se afirma aquí
        // que se notificó para no inducir a error si el envío falló.
        TempData[error is null ? "Exito" : "Error"] =
            error ?? "Registro aprobado. La cuenta quedó activa.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(string id)
    {
        var error = await _api.RechazarAsync(id);
        TempData[error is null ? "Exito" : "Error"] =
            error ?? "Registro rechazado. Se intentó notificar al usuario por correo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReenviarInvitacion(string id)
    {
        var resultado = await _api.ReenviarInvitacionAsync(id);
        if (resultado.Error is not null || resultado.Token is null)
        {
            TempData["Error"] = resultado.Error ?? "No se pudo reenviar la invitación.";
            return RedirectToAction(nameof(Index));
        }

        if (await EnviarInvitacionAsync(resultado))
        {
            TempData["Exito"] = $"Invitación reenviada a {resultado.Email}.";
        }
        else
        {
            TempData["Error"] = $"No se pudo enviar el correo de invitación a {resultado.Email}: " +
                                "el servicio de correo no está disponible (revisá el token de Gmail).";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarRecuperacion(string id)
    {
        var resultado = await _api.EnviarRecuperacionAsync(id);
        if (resultado.Error is not null || resultado.Token is null)
        {
            TempData["Error"] = resultado.Error ?? "No se pudo generar el enlace de recuperación.";
            return RedirectToAction(nameof(Index));
        }

        if (await EnviarCorreoRecuperacionAsync(resultado))
        {
            TempData["Exito"] = $"Enlace de recuperación de contraseña enviado a {resultado.Email}.";
        }
        else
        {
            TempData["Error"] = $"No se pudo enviar el correo de recuperación a {resultado.Email}: " +
                                "el servicio de correo no está disponible.";
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Arma el enlace de restablecimiento (ruta del MVC) y envía el correo de recuperación (best-effort).</summary>
    private async Task<bool> EnviarCorreoRecuperacionAsync(ResultadoInvitacion datos)
    {
        try
        {
            var urlReset = Url.Action("Restablecer", "Account",
                new { area = "", token = datos.Token }, Request.Scheme)!;
            var usuario = new ApplicationUser { Email = datos.Email, NombreCompleto = datos.NombreCompleto ?? "" };
            await _invitaciones.EnviarCorreoRecuperacionAsync(usuario, urlReset);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar el correo de recuperación a {Email}.", datos.Email);
            return false;
        }
    }

    /// <summary>
    /// Arma el enlace de activación (ruta del MVC) y envía el correo de invitación.
    /// Devuelve true si se envió; false si el envío falló (best-effort: no debe tumbar
    /// la operación, p. ej. con el token de Gmail caducado).
    /// </summary>
    private async Task<bool> EnviarInvitacionAsync(ResultadoInvitacion datos)
    {
        try
        {
            var urlActivacion = Url.Action("Activar", "Account",
                new { area = "", token = datos.Token }, Request.Scheme)!;
            var usuario = new ApplicationUser { Email = datos.Email, NombreCompleto = datos.NombreCompleto ?? "" };
            await _invitaciones.EnviarCorreoInvitacionAsync(usuario, urlActivacion);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar el correo de invitación a {Email}.", datos.Email);
            return false;
        }
    }

    private static UsuarioRequest MapearRequest(UsuarioFormViewModel vm) => new()
    {
        NombreCompleto = vm.NombreCompleto,
        Email = vm.Email,
        Rol = vm.Rol,
        CompaniaIds = vm.CompaniaIds
    };

    private async Task CargarListasAsync(UsuarioFormViewModel vm)
    {
        vm.RolesDisponibles = _roleManager.Roles
            .OrderBy(r => r.Name)
            .Select(r => new SelectListItem(r.Name, r.Name))
            .ToList();

        vm.CompaniasDisponibles = (await _companias.ListarAsync())
            .Where(c => c.Activa)
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()));
    }
}
