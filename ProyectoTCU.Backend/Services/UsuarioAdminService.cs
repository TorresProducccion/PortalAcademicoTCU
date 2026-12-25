using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services.Correo;

namespace ProyectoTCU.Backend.Services;

public class UsuarioAdminService : IUsuarioAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly IInvitacionService _invitaciones;
    private readonly IAuditoriaService _auditoria;
    private readonly IUsuarioActual _usuarioActual;
    private readonly IServicioCorreo _correo;
    private readonly ILogger<UsuarioAdminService> _logger;

    public UsuarioAdminService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        IInvitacionService invitaciones,
        IAuditoriaService auditoria,
        IUsuarioActual usuarioActual,
        IServicioCorreo correo,
        ILogger<UsuarioAdminService> logger)
    {
        _userManager = userManager;
        _db = db;
        _invitaciones = invitaciones;
        _auditoria = auditoria;
        _usuarioActual = usuarioActual;
        _correo = correo;
        _logger = logger;
    }

    public async Task<PagedResult<UsuarioListadoDto>> ListarAsync(
        string? buscar, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var query = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var term = buscar.Trim();
            query = query.Where(u =>
                u.NombreCompleto.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var usuarios = await query
            .OrderBy(u => u.NombreCompleto)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var ids = usuarios.Select(u => u.Id).ToList();
        var companiasPorUsuario = await _db.UsuarioCompanias
            .AsNoTracking()
            .Where(uc => ids.Contains(uc.UsuarioId))
            .Include(uc => uc.Compania)
            .ToListAsync(ct);

        var items = new List<UsuarioListadoDto>();
        foreach (var usuario in usuarios)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            items.Add(new UsuarioListadoDto
            {
                Usuario = usuario,
                Rol = roles.FirstOrDefault(),
                Companias = companiasPorUsuario
                    .Where(uc => uc.UsuarioId == usuario.Id)
                    .Select(uc => uc.Compania!.Nombre)
                    .ToList()
            });
        }

        return new PagedResult<UsuarioListadoDto>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<(ApplicationUser? Usuario, string? Rol, List<int> CompaniaIds)> ObtenerAsync(
        string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return (null, null, new List<int>());

        var roles = await _userManager.GetRolesAsync(usuario);
        var companiaIds = await _db.UsuarioCompanias
            .Where(uc => uc.UsuarioId == id)
            .Select(uc => uc.CompaniaId)
            .ToListAsync(ct);

        return (usuario, roles.FirstOrDefault(), companiaIds);
    }

    public async Task<(ApplicationUser? Usuario, string? Token, string? Error)> CrearAsync(
        UsuarioAdminInput input, CancellationToken ct = default)
    {
        var email = input.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return (null, null, $"Ya existe un usuario con el correo {email}.");
        }

        var usuario = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            NombreCompleto = input.NombreCompleto.Trim(),
            Estado = EstadoCuenta.PendienteActivacion
        };

        // Sin contraseña: la define el usuario al activar la cuenta.
        var resultado = await _userManager.CreateAsync(usuario);
        if (!resultado.Succeeded)
        {
            return (null, null, string.Join(" ", resultado.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(usuario, input.Rol);
        await AsignarCompaniasAsync(usuario.Id, input.CompaniaIds, ct);

        var token = await _invitaciones.EmitirAsync(usuario, ct);

        await _auditoria.RegistrarAsync("Crear", "Usuario", usuario.Id,
            $"Se creó el usuario «{usuario.NombreCompleto}» ({email}) con rol {input.Rol}; invitación emitida.", ct);

        return (usuario, token, null);
    }

    public async Task<string?> ActualizarAsync(string id, UsuarioAdminInput input, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return "El usuario no existe.";

        if (id == _usuarioActual.UsuarioId && input.Rol != "Administrador")
        {
            return "No puedes quitarte a ti mismo el rol de Administrador.";
        }

        usuario.NombreCompleto = input.NombreCompleto.Trim();
        await _userManager.UpdateAsync(usuario);

        // Reemplazar rol (modelo de un rol por usuario).
        var rolesActuales = await _userManager.GetRolesAsync(usuario);
        if (!rolesActuales.Contains(input.Rol))
        {
            await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
            await _userManager.AddToRoleAsync(usuario, input.Rol);
        }

        // Reemplazar compañías.
        var actuales = await _db.UsuarioCompanias.Where(uc => uc.UsuarioId == id).ToListAsync(ct);
        _db.UsuarioCompanias.RemoveRange(actuales);
        await _db.SaveChangesAsync(ct);
        await AsignarCompaniasAsync(id, input.CompaniaIds, ct);

        await _auditoria.RegistrarAsync("Actualizar", "Usuario", id,
            $"Se actualizó el usuario «{usuario.NombreCompleto}» (rol: {input.Rol}, compañías: {input.CompaniaIds.Count}).", ct);

        return null;
    }

    public async Task<string?> DesactivarAsync(string id, CancellationToken ct = default)
    {
        if (id == _usuarioActual.UsuarioId)
        {
            return "No puedes desactivar tu propia cuenta.";
        }

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return "El usuario no existe.";

        usuario.Estado = EstadoCuenta.Inactivo;
        await _userManager.UpdateAsync(usuario);

        // Invalida las cookies de sesión existentes del usuario.
        await _userManager.UpdateSecurityStampAsync(usuario);

        await _auditoria.RegistrarAsync("Desactivar", "Usuario", id,
            $"Se desactivó el usuario «{usuario.NombreCompleto}» ({usuario.Email}).", ct);

        return null;
    }

    public async Task<string?> ReactivarAsync(string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return "El usuario no existe.";

        if (usuario.Estado != EstadoCuenta.Inactivo)
        {
            return "Solo se pueden reactivar usuarios desactivados.";
        }

        usuario.Estado = EstadoCuenta.Activo;
        await _userManager.UpdateAsync(usuario);

        await _auditoria.RegistrarAsync("Reactivar", "Usuario", id,
            $"Se reactivó el usuario «{usuario.NombreCompleto}» ({usuario.Email}).", ct);

        return null;
    }

    public async Task<(string? Token, string? Error)> ReenviarInvitacionAsync(string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return (null, "El usuario no existe.");

        if (usuario.Estado != EstadoCuenta.PendienteActivacion)
        {
            return (null, "Solo se puede reenviar la invitación a usuarios pendientes de activación.");
        }

        var token = await _invitaciones.EmitirAsync(usuario, ct);

        await _auditoria.RegistrarAsync("ReenviarInvitacion", "Usuario", id,
            $"Se reenvió la invitación a {usuario.Email}.", ct);

        return (token, null);
    }

    public async Task<(string? Token, string? Error)> EnviarRecuperacionAsync(string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return (null, "El usuario no existe.");

        if (string.IsNullOrWhiteSpace(usuario.Email))
        {
            return (null, "El usuario no tiene un correo asociado.");
        }

        // La recuperación aplica a cuentas que ya pueden/podrán iniciar sesión: Activo o Inactivo.
        // PendienteActivacion → usar «Reenviar invitación»; PendienteAprobacion/Rechazado → no aplica.
        if (usuario.Estado is not (EstadoCuenta.Activo or EstadoCuenta.Inactivo))
        {
            return (null, "Solo se puede enviar recuperación a cuentas activas o desactivadas. " +
                          "Para cuentas pendientes de activación usá «Reenviar invitación».");
        }

        // Reutiliza el token de invitación (SHA-256, expira en 15 días, un solo uso, revoca anteriores).
        var token = await _invitaciones.EmitirAsync(usuario, ct);

        await _auditoria.RegistrarAsync("EnviarRecuperacion", "Usuario", id,
            $"Se generó un enlace de recuperación de contraseña para «{usuario.NombreCompleto}» ({usuario.Email}).", ct);

        return (token, null);
    }

    // ===== Auto-registro público con aprobación administrativa (solo Lector) =====

    public async Task<string?> RegistrarLectorAsync(RegistroInput input, CancellationToken ct = default)
    {
        var email = input.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return $"Ya existe una cuenta con el correo {email}.";
        }

        var usuario = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = input.NombreCompleto.Trim(),
            // Bloqueado hasta que el Administrador apruebe el registro.
            Estado = EstadoCuenta.PendienteAprobacion
        };

        // El usuario define su contraseña en el registro (sujeta a las políticas
        // de Identity + el validador de historial de contraseñas).
        var resultado = await _userManager.CreateAsync(usuario, input.Password);
        if (!resultado.Succeeded)
        {
            return string.Join(" ", resultado.Errors.Select(e => e.Description));
        }

        // El rol se fija SIEMPRE como Lector (el registrante no puede elevarlo).
        await _userManager.AddToRoleAsync(usuario, "Lector");

        // Notificación al solicitante: su solicitud quedó registrada y pendiente de aprobación.
        // Best-effort: un fallo de correo no debe tumbar el registro. El resultado se audita.
        var correoEnviado = await EnviarCorreoRegistroRecibidoAsync(usuario, ct);

        await _auditoria.RegistrarAsync("Registro", "Usuario", usuario.Id,
            $"Auto-registro de «{usuario.NombreCompleto}» ({email}); pendiente de aprobación. " +
            $"Correo de confirmación: {(correoEnviado ? "enviado" : "no enviado")}.", ct);

        return null;
    }

    /// <summary>Confirma al solicitante que su registro fue recibido (best-effort). Devuelve true si se envió.</summary>
    private async Task<bool> EnviarCorreoRegistroRecibidoAsync(ApplicationUser usuario, CancellationToken ct)
    {
        try
        {
            var cuerpo = $"""
                <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
                  <h2 style="color:#2C74B3;margin-top:0">Recibimos tu solicitud</h2>
                  <p>Hola <strong>{usuario.NombreCompleto}</strong>:</p>
                  <p>Tu solicitud de registro en el portal académico <strong>El Niño y la Bola</strong> fue recibida y está <strong>pendiente de aprobación</strong> por un administrador.</p>
                  <p>Te avisaremos por este mismo medio cuando tu cuenta sea aprobada o si la solicitud es rechazada.</p>
                </div>
                """;
            await _correo.EnviarAsync(usuario.Email!, "Recibimos tu solicitud de registro — El Niño y la Bola", cuerpo, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registro creado, pero no se pudo enviar el correo de confirmación a {Email}.", usuario.Email);
            return false;
        }
    }

    public async Task<string?> AprobarRegistroAsync(string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return "El usuario no existe.";

        // Se admite aprobar un registro pendiente o uno previamente rechazado (el Admin
        // puede revertir un rechazo). Cualquier otro estado no corresponde a este flujo.
        if (usuario.Estado is not (EstadoCuenta.PendienteAprobacion or EstadoCuenta.Rechazado))
        {
            return "Solo se pueden aprobar registros pendientes o previamente rechazados.";
        }

        usuario.Estado = EstadoCuenta.Activo;
        usuario.FechaActivacion ??= DateTime.UtcNow;
        await _userManager.UpdateAsync(usuario);

        // El correo es best-effort: la aprobación NO debe fallar si el envío falla
        // (p. ej. token de Gmail caducado). El resultado se deja en la auditoría.
        var correoEnviado = await EnviarCorreoAprobacionAsync(usuario, ct);

        await _auditoria.RegistrarAsync("AprobarRegistro", "Usuario", id,
            $"Se aprobó el registro de «{usuario.NombreCompleto}» ({usuario.Email}). " +
            $"Correo de aprobación: {(correoEnviado ? "enviado" : "no enviado")}.", ct);

        return null;
    }

    public async Task<string?> RechazarRegistroAsync(string id, CancellationToken ct = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null) return "El usuario no existe.";

        if (usuario.Estado != EstadoCuenta.PendienteAprobacion)
        {
            return "Solo se pueden rechazar registros pendientes de aprobación.";
        }

        usuario.Estado = EstadoCuenta.Rechazado;
        await _userManager.UpdateAsync(usuario);

        // Notificación al usuario, best-effort (igual que la aprobación): un fallo de
        // envío NO debe tumbar el rechazo. El resultado queda en la auditoría.
        var correoEnviado = await EnviarCorreoRechazoAsync(usuario, ct);

        await _auditoria.RegistrarAsync("RechazarRegistro", "Usuario", id,
            $"Se rechazó el registro de «{usuario.NombreCompleto}» ({usuario.Email}). " +
            $"Correo de rechazo: {(correoEnviado ? "enviado" : "no enviado")}.", ct);

        return null;
    }

    /// <summary>Envía el correo de aprobación (best-effort). Devuelve true si se envió.</summary>
    private async Task<bool> EnviarCorreoAprobacionAsync(ApplicationUser usuario, CancellationToken ct)
    {
        try
        {
            var cuerpo = $"""
                <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
                  <h2 style="color:#5BA82E;margin-top:0">Cuenta aprobada</h2>
                  <p>Hola <strong>{usuario.NombreCompleto}</strong>:</p>
                  <p>Tu registro en el portal académico <strong>El Niño y la Bola</strong> fue aprobado por un administrador.</p>
                  <p>Ya puedes iniciar sesión con tu correo <strong>{usuario.Email}</strong> y la contraseña que definiste al registrarte.</p>
                </div>
                """;
            await _correo.EnviarAsync(usuario.Email!, "Tu cuenta fue aprobada — El Niño y la Bola", cuerpo, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registro aprobado, pero no se pudo enviar el correo de aprobación a {Email}.", usuario.Email);
            return false;
        }
    }

    /// <summary>Envía el correo de rechazo de la solicitud (best-effort). Devuelve true si se envió.</summary>
    private async Task<bool> EnviarCorreoRechazoAsync(ApplicationUser usuario, CancellationToken ct)
    {
        try
        {
            var cuerpo = $"""
                <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
                  <h2 style="color:#C9302C;margin-top:0">Solicitud de registro rechazada</h2>
                  <p>Hola <strong>{usuario.NombreCompleto}</strong>:</p>
                  <p>Tu solicitud de registro en el portal académico <strong>El Niño y la Bola</strong> fue revisada y, lamentablemente, <strong>no fue aprobada</strong> por un administrador.</p>
                  <p>Si considerás que se trata de un error, podés comunicarte con la administración del portal.</p>
                </div>
                """;
            await _correo.EnviarAsync(usuario.Email!, "Estado de tu solicitud de registro — El Niño y la Bola", cuerpo, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registro rechazado, pero no se pudo enviar el correo de rechazo a {Email}.", usuario.Email);
            return false;
        }
    }

    private async Task AsignarCompaniasAsync(string usuarioId, IEnumerable<int> companiaIds, CancellationToken ct)
    {
        foreach (var companiaId in companiaIds.Distinct())
        {
            _db.UsuarioCompanias.Add(new UsuarioCompania
            {
                UsuarioId = usuarioId,
                CompaniaId = companiaId
            });
        }
        await _db.SaveChangesAsync(ct);
    }
}
