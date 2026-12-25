using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services.Correo;

namespace ProyectoTCU.Backend.Services;

public class InvitacionService : IInvitacionService
{
    /// <summary>Vigencia del enlace de activación (regla de negocio confirmada).</summary>
    public const int DiasDeVigencia = 15;

    private readonly ApplicationDbContext _db;
    private readonly IServicioCorreo _correo;
    private readonly IUsuarioActual _usuarioActual;

    public InvitacionService(ApplicationDbContext db, IServicioCorreo correo, IUsuarioActual usuarioActual)
    {
        _db = db;
        _correo = correo;
        _usuarioActual = usuarioActual;
    }

    public async Task<string> EmitirAsync(ApplicationUser usuario, CancellationToken ct = default)
    {
        // Revocar invitaciones pendientes anteriores del mismo usuario.
        var pendientes = await _db.InvitacionesActivacion
            .Where(i => i.UsuarioId == usuario.Id && i.Estado == EstadoInvitacion.Pendiente)
            .ToListAsync(ct);
        foreach (var anterior in pendientes)
        {
            anterior.Estado = EstadoInvitacion.Revocada;
        }

        // Token aleatorio en claro (va en el enlace); solo se persiste su hash.
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        _db.InvitacionesActivacion.Add(new InvitacionActivacion
        {
            UsuarioId = usuario.Id,
            TokenHash = CalcularHash(token),
            FechaEmision = DateTime.UtcNow,
            FechaExpiracion = DateTime.UtcNow.AddDays(DiasDeVigencia),
            Estado = EstadoInvitacion.Pendiente,
            EmitidaPorId = _usuarioActual.UsuarioId
        });

        await _db.SaveChangesAsync(ct);
        return token;
    }

    public async Task<(ApplicationUser? Usuario, string? Error)> ValidarTokenAsync(string token, CancellationToken ct = default)
    {
        var invitacion = await BuscarPorTokenAsync(token, ct);
        if (invitacion is null)
        {
            return (null, "El enlace de activación no es válido.");
        }

        if (invitacion.Estado == EstadoInvitacion.Usada)
        {
            return (null, "Este enlace ya fue utilizado. Si olvidaste tu contraseña, contacta al administrador.");
        }

        if (invitacion.Estado == EstadoInvitacion.Revocada)
        {
            return (null, "Este enlace fue reemplazado por una invitación más reciente. Revisa tu correo.");
        }

        if (invitacion.FechaExpiracion < DateTime.UtcNow)
        {
            if (invitacion.Estado != EstadoInvitacion.Expirada)
            {
                invitacion.Estado = EstadoInvitacion.Expirada;
                await _db.SaveChangesAsync(ct);
            }
            return (null, $"El enlace expiró (vigencia de {DiasDeVigencia} días). Pide al administrador que reenvíe la invitación.");
        }

        return (invitacion.Usuario, null);
    }

    public async Task MarcarUsadaAsync(string token, CancellationToken ct = default)
    {
        var invitacion = await BuscarPorTokenAsync(token, ct);
        if (invitacion is null) return;

        invitacion.Estado = EstadoInvitacion.Usada;
        invitacion.FechaUso = DateTime.UtcNow;

        // Defensa en profundidad: cualquier otra invitación pendiente del mismo usuario
        // queda revocada de inmediato, para que no exista un segundo enlace activable.
        var otrasPendientes = await _db.InvitacionesActivacion
            .Where(i => i.UsuarioId == invitacion.UsuarioId
                     && i.Id != invitacion.Id
                     && i.Estado == EstadoInvitacion.Pendiente)
            .ToListAsync(ct);
        foreach (var otra in otrasPendientes)
        {
            otra.Estado = EstadoInvitacion.Revocada;
        }

        await _db.SaveChangesAsync(ct);
    }

    public Task EnviarCorreoInvitacionAsync(ApplicationUser usuario, string urlActivacion, CancellationToken ct = default)
    {
        var cuerpo = $"""
            <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
              <h2 style="color:#2C74B3;margin-top:0">El Niño y la Bola</h2>
              <p>Hola <strong>{usuario.NombreCompleto}</strong>:</p>
              <p>El administrador creó una cuenta para ti en el portal académico.</p>
              <p><strong>Tu usuario:</strong> {usuario.Email}</p>
              <p>Para activarla y establecer tu contraseña, haz clic en el siguiente enlace:</p>
              <p style="text-align:center;margin:24px 0">
                <a href="{urlActivacion}" style="background:#2C74B3;color:#fff;padding:10px 22px;border-radius:50rem;text-decoration:none">Activar mi cuenta</a>
              </p>
              <p style="color:#9A9DA6;font-size:13px">Este enlace vence en <strong>{DiasDeVigencia} días</strong>. Si no solicitaste esta cuenta, ignora este correo.</p>
            </div>
            """;

        return _correo.EnviarAsync(usuario.Email!, "Activa tu cuenta — El Niño y la Bola", cuerpo, ct);
    }

    public Task EnviarCorreoRecuperacionAsync(ApplicationUser usuario, string urlReset, CancellationToken ct = default)
    {
        var cuerpo = $"""
            <div style="font-family:Arial,sans-serif;max-width:520px;margin:auto;border:1px solid #E7EAEF;border-radius:12px;padding:24px">
              <h2 style="color:#2C74B3;margin-top:0">Restablecer contraseña</h2>
              <p>Hola <strong>{usuario.NombreCompleto}</strong>:</p>
              <p>Un administrador del portal académico <strong>El Niño y la Bola</strong> generó un enlace para que restablezcas tu contraseña.</p>
              <p style="text-align:center;margin:24px 0">
                <a href="{urlReset}" style="background:#2C74B3;color:#fff;padding:10px 22px;border-radius:50rem;text-decoration:none">Restablecer mi contraseña</a>
              </p>
              <p style="color:#9A9DA6;font-size:13px">Este enlace vence en <strong>{DiasDeVigencia} días</strong> y es de un solo uso. Si no solicitaste este cambio, ignora este correo.</p>
            </div>
            """;

        return _correo.EnviarAsync(usuario.Email!, "Restablecer tu contraseña — El Niño y la Bola", cuerpo, ct);
    }

    private Task<InvitacionActivacion?> BuscarPorTokenAsync(string token, CancellationToken ct) =>
        _db.InvitacionesActivacion
            .Include(i => i.Usuario)
            .FirstOrDefaultAsync(i => i.TokenHash == CalcularHash(token), ct);

    private static string CalcularHash(string token) =>
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
