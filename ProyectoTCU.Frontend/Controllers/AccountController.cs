using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Frontend.Models.ViewModels;

namespace ProyectoTCU.Frontend.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditoriaService _auditoria;
    private readonly IInvitacionService _invitaciones;
    private readonly IHistorialContrasenaService _historial;
    private readonly IMiCuentaService _miCuenta;
    private readonly IUsuarioAdminService _usuarioAdmin;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IAuditoriaService auditoria,
        IInvitacionService invitaciones,
        IHistorialContrasenaService historial,
        IMiCuentaService miCuenta,
        IUsuarioAdminService usuarioAdmin)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _auditoria = auditoria;
        _invitaciones = invitaciones;
        _historial = historial;
        _miCuenta = miCuenta;
        _usuarioAdmin = usuarioAdmin;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> MiCuenta()
    {
        var usuario = await _userManager.GetUserAsync(User);
        if (usuario is null) return Challenge();

        var roles = await _userManager.GetRolesAsync(usuario);
        var vm = new MiCuentaViewModel
        {
            Usuario = usuario,
            Rol = roles.FirstOrDefault() ?? "—",
            Companias = await _miCuenta.MisCompaniasAsync(usuario.Id),
            Comentarios = await _miCuenta.MisComentariosAsync(usuario.Id),
            Descargas = await _miCuenta.MisDescargasAsync(usuario.Id)
        };
        return View(vm);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedireccionPorRol(returnUrl);
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null) =>
        ProcesarLoginAsync(model, returnUrl, soloStaff: false, vista: "Login");

    // ===== Login administrativo (Administrador / Coordinador / Tutor) =====

    [HttpGet]
    [AllowAnonymous]
    public IActionResult LoginAdmin(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedireccionPorRol(returnUrl);
        }
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> LoginAdmin(LoginViewModel model, string? returnUrl = null) =>
        ProcesarLoginAsync(model, returnUrl, soloStaff: true, vista: "LoginAdmin");

    /// <summary>
    /// Lógica de inicio de sesión compartida por el login de lectores y el administrativo.
    /// <paramref name="soloStaff"/> = true exige rol Administrador/Coordinador/Tutor (rechaza Lectores).
    /// <paramref name="vista"/> es la vista a re-renderizar ante un error de validación.
    /// </summary>
    private async Task<IActionResult> ProcesarLoginAsync(LoginViewModel model, string? returnUrl, bool soloStaff, string vista)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(vista, model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);

        // Anti-enumeración (OWASP): si el correo no existe, mensaje genérico — no se revela
        // que la cuenta no está registrada.
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            await _auditoria.RegistrarAsync("InicioSesionFallido", "Sesion", null,
                $"Intento de inicio de sesión con correo no registrado: {model.Email}.");
            return View(vista, model);
        }

        // Validar la contraseña PRIMERO (con bloqueo por intentos). El estado de la cuenta
        // (pendiente/rechazada/inactiva) SOLO se revela si la contraseña es correcta, para que
        // un atacante sin la clave no pueda enumerar cuentas ni distinguir sus estados.
        var result = await _signInManager.CheckPasswordSignInAsync(
            user, model.Password, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Cuenta bloqueada temporalmente por intentos fallidos. Inténtalo más tarde."
                : "Correo o contraseña incorrectos.");
            await _auditoria.RegistrarAsync("InicioSesionFallido", "Sesion", user.Id,
                $"Intento de inicio de sesión fallido para {model.Email}.");
            return View(vista, model);
        }

        // Contraseña correcta: ahora sí evaluamos el estado del ciclo de vida de la cuenta.
        if (user.Estado != Backend.Models.Enums.EstadoCuenta.Activo)
        {
            var mensaje = user.Estado switch
            {
                Backend.Models.Enums.EstadoCuenta.PendienteActivacion =>
                    "Tu cuenta aún no ha sido activada. Revisa el correo de invitación.",
                Backend.Models.Enums.EstadoCuenta.Inactivo =>
                    "Tu cuenta está desactivada. Contacta al administrador.",
                Backend.Models.Enums.EstadoCuenta.PendienteAprobacion =>
                    "Tu registro está pendiente de aprobación por un administrador.",
                Backend.Models.Enums.EstadoCuenta.Rechazado =>
                    "Tu solicitud de registro fue rechazada. Contacta al administrador.",
                _ => "Tu cuenta no está disponible. Contacta al administrador."
            };
            ModelState.AddModelError(string.Empty, mensaje);
            return View(vista, model);
        }

        // En el login administrativo, solo entran roles de gestión: un Lector se rechaza aquí,
        // sin emitir cookie.
        if (soloStaff)
        {
            var esStaff = await _userManager.IsInRoleAsync(user, "Administrador")
                       || await _userManager.IsInRoleAsync(user, "Coordinador")
                       || await _userManager.IsInRoleAsync(user, "Tutor");
            if (!esStaff)
            {
                ModelState.AddModelError(string.Empty,
                    "Esta cuenta no tiene acceso al panel administrativo. Iniciá sesión en el acceso de lectores.");
                await _auditoria.RegistrarAsync("InicioSesionDenegado", "Sesion", user.Id,
                    $"Cuenta sin rol de gestión intentó usar el login administrativo ({model.Email}).");
                return View(vista, model);
            }
        }

        // --- Sesión única ---
        // Rotar el sello de seguridad invalida cualquier cookie emitida antes (otros
        // dispositivos): el SecurityStampValidator las rechazará en su siguiente validación.
        // Luego se emite la cookie de ESTA sesión con el sello nuevo, dejando válida solo la
        // más reciente.
        await _userManager.UpdateSecurityStampAsync(user);
        await _signInManager.SignInAsync(user, model.RememberMe);

        user.UltimoAcceso = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        await _auditoria.RegistrarAsync("InicioSesion", "Sesion", user.Id,
            $"Inicio de sesión correcto de {model.Email} ({(soloStaff ? "acceso administrativo" : "acceso lectores")}).");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        if (await _userManager.IsInRoleAsync(user, "Administrador"))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
        if (await _userManager.IsInRoleAsync(user, "Coordinador") ||
            await _userManager.IsInRoleAsync(user, "Tutor"))
        {
            return RedirectToAction("Index", "Publicaciones", new { area = "Admin" });
        }
        return RedirectToAction("Index", "Home");
    }

    // ===== Auto-registro público (crea cuenta de Lector pendiente de aprobación) =====

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Registro()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new RegistroViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _usuarioAdmin.RegistrarLectorAsync(new RegistroInput
        {
            NombreCompleto = model.NombreCompleto,
            Email = model.Email,
            Password = model.Password
        });

        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["Exito"] = "Tu registro fue enviado. Un administrador debe aprobarlo; " +
                            "recibirás un correo cuando tu cuenta esté activa.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var usuarioId = _userManager.GetUserId(User);
        await _signInManager.SignOutAsync();

        await _auditoria.RegistrarAsync("CierreSesion", "Sesion", usuarioId, "Cierre de sesión.");

        return RedirectToAction("Index", "Home");
    }

    // El acceso denegado se muestra con la página de error amigable unificada (/Error/403).
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => Redirect("/Error/403");

    // ===== Activación de cuenta (enlace del correo de invitación) =====

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Activar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return NotFound();

        var (usuario, error) = await _invitaciones.ValidarTokenAsync(token);
        if (usuario is null)
        {
            ViewData["MensajeError"] = error;
            return View("ActivacionInvalida");
        }

        // Defensa en profundidad: solo cuentas en PendienteActivacion se activan por este
        // flujo. Evita activar (o re-activar) cuentas inactivas/rechazadas/ya activas que
        // tuvieran una invitación colgada. Respuesta genérica, sin revelar el estado real.
        if (usuario.Estado != Backend.Models.Enums.EstadoCuenta.PendienteActivacion)
        {
            ViewData["MensajeError"] = "Este enlace de activación no está disponible.";
            return View("ActivacionInvalida");
        }

        return View(new ActivarCuentaViewModel { Token = token, Email = usuario.Email });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activar(ActivarCuentaViewModel model)
    {
        var (usuario, error) = await _invitaciones.ValidarTokenAsync(model.Token);
        if (usuario is null)
        {
            ViewData["MensajeError"] = error;
            return View("ActivacionInvalida");
        }

        // Defensa en profundidad: solo se activa una cuenta en PendienteActivacion.
        if (usuario.Estado != Backend.Models.Enums.EstadoCuenta.PendienteActivacion)
        {
            await _auditoria.RegistrarAsync("ActivacionRechazada", "Usuario", usuario.Id,
                $"Intento de activación de una cuenta en estado {usuario.Estado}.");
            ViewData["MensajeError"] = "Este enlace de activación no está disponible.";
            return View("ActivacionInvalida");
        }

        model.Email = usuario.Email;
        if (!ModelState.IsValid) return View(model);

        // Establecer la contraseña (corre las validaciones de Identity + historial).
        var resultado = await _userManager.AddPasswordAsync(usuario, model.Password);
        if (!resultado.Succeeded)
        {
            foreach (var e in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, e.Description);
            }
            return View(model);
        }

        usuario.Estado = Backend.Models.Enums.EstadoCuenta.Activo;
        usuario.EmailConfirmed = true;
        usuario.FechaActivacion = DateTime.UtcNow;
        await _userManager.UpdateAsync(usuario);

        await _historial.RegistrarAsync(usuario);
        await _invitaciones.MarcarUsadaAsync(model.Token);

        await _auditoria.RegistrarAsync("ActivarCuenta", "Usuario", usuario.Id,
            $"El usuario {usuario.Email} activó su cuenta y estableció su contraseña.");

        TempData["Exito"] = "Tu cuenta fue activada. Ya puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    // ===== Recuperación de contraseña (enlace generado por el Administrador) =====

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Restablecer(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return NotFound();

        var (usuario, error) = await _invitaciones.ValidarTokenAsync(token);
        if (usuario is null)
        {
            ViewData["MensajeError"] = error;
            return View("ActivacionInvalida");
        }

        return View(new ActivarCuentaViewModel { Token = token, Email = usuario.Email });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restablecer(ActivarCuentaViewModel model)
    {
        var (usuario, error) = await _invitaciones.ValidarTokenAsync(model.Token);
        if (usuario is null)
        {
            ViewData["MensajeError"] = error;
            return View("ActivacionInvalida");
        }

        model.Email = usuario.Email;
        if (!ModelState.IsValid) return View(model);

        // ResetPassword es atómico (no deja al usuario sin contraseña si falla) y corre los
        // validadores de Identity + el de historial (no reutilizar las últimas 3). Sirve tanto
        // si el usuario ya tenía contraseña como si no.
        var tokenReset = await _userManager.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _userManager.ResetPasswordAsync(usuario, tokenReset, model.Password);
        if (!resultado.Succeeded)
        {
            foreach (var e in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, e.Description);
            }
            return View(model);
        }

        // Si la cuenta nunca se activó, esta recuperación también la deja activa.
        if (usuario.Estado == Backend.Models.Enums.EstadoCuenta.PendienteActivacion)
        {
            usuario.Estado = Backend.Models.Enums.EstadoCuenta.Activo;
            usuario.FechaActivacion = DateTime.UtcNow;
        }
        usuario.EmailConfirmed = true;
        await _userManager.UpdateAsync(usuario);

        await _userManager.UpdateSecurityStampAsync(usuario);   // invalida sesiones previas
        await _historial.RegistrarAsync(usuario);
        await _invitaciones.MarcarUsadaAsync(model.Token);       // enlace de un solo uso

        await _auditoria.RegistrarAsync("RestablecerContrasena", "Usuario", usuario.Id,
            $"El usuario {usuario.Email} restableció su contraseña mediante el enlace de recuperación.");

        TempData["Exito"] = "Tu contraseña fue restablecida. Ya puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    // ===== Cambio de contraseña (usuario autenticado) =====

    [HttpGet]
    [Authorize]
    public IActionResult CambiarContrasena() => View(new CambiarContrasenaViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var usuario = await _userManager.GetUserAsync(User);
        if (usuario is null) return Challenge();

        // ChangePassword corre el validador de historial (últimas 3).
        var resultado = await _userManager.ChangePasswordAsync(usuario, model.PasswordActual, model.PasswordNueva);
        if (!resultado.Succeeded)
        {
            foreach (var e in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty,
                    e.Code == "PasswordMismatch" ? "La contraseña actual es incorrecta." : e.Description);
            }
            return View(model);
        }

        await _historial.RegistrarAsync(usuario);
        await _signInManager.RefreshSignInAsync(usuario);

        await _auditoria.RegistrarAsync("CambiarContrasena", "Usuario", usuario.Id,
            $"El usuario {usuario.Email} cambió su contraseña.");

        TempData["Exito"] = "Contraseña actualizada correctamente.";
        return RedirectToAction(nameof(CambiarContrasena));
    }

    private IActionResult RedireccionPorRol(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (User.IsInRole("Administrador"))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        if (User.IsInRole("Coordinador") || User.IsInRole("Tutor"))
        {
            return RedirectToAction("Index", "Publicaciones", new { area = "Admin" });
        }

        return RedirectToAction("Index", "Home");
    }
}
