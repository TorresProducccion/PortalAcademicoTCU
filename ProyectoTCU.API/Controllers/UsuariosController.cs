using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Services;
using ProyectoTCU.Contracts.Dtos;
using ProyectoTCU.Contracts.Requests;
using ProyectoTCU.Contracts.Responses;

namespace ProyectoTCU.API.Controllers;

/// <summary>
/// API REST de Usuarios (tercer módulo migrado, Fase 3). Reutiliza el servicio de dominio
/// `IUsuarioAdminService` (que se apoya en Identity/`UserManager`). Autorización por JWT
/// (rol Administrador), equivalente al `[Authorize(Roles="Administrador")]` del MVC.
///
/// El correo de INVITACIÓN lo envía el MVC (el enlace de activación es una ruta del MVC):
/// aquí Crear/ReenviarInvitacion solo devuelven el token. El correo de APROBACIÓN sí lo
/// envía el servicio de dominio (no necesita URL).
/// </summary>
[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = "Administrador")]
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioAdminService _service;

    public UsuariosController(IUsuarioAdminService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioDto>>> Listar(CancellationToken ct)
    {
        // El MVC carga todo y DataTables pagina/busca en el cliente.
        var resultado = await _service.ListarAsync(null, 1, int.MaxValue, ct);
        return Ok(resultado.Items.Select(MapListado));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UsuarioDto>> Obtener(string id, CancellationToken ct)
    {
        var (usuario, rol, companiaIds) = await _service.ObtenerAsync(id, ct);
        return usuario is null ? NotFound() : Ok(MapDetalle(usuario, rol, companiaIds));
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] UsuarioRequest req, CancellationToken ct)
    {
        var (usuario, token, error) = await _service.CrearAsync(MapInput(req), ct);
        if (usuario is null || token is null)
        {
            return BadRequest(new { error = error ?? "No se pudo crear el usuario." });
        }

        return Ok(new InvitacionResponse
        {
            Token = token,
            Email = usuario.Email!,
            NombreCompleto = usuario.NombreCompleto
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(string id, [FromBody] UsuarioRequest req, CancellationToken ct)
    {
        var error = await _service.ActualizarAsync(id, MapInput(req), ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id}/desactivar")]
    public async Task<IActionResult> Desactivar(string id, CancellationToken ct)
    {
        var error = await _service.DesactivarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id}/reactivar")]
    public async Task<IActionResult> Reactivar(string id, CancellationToken ct)
    {
        var error = await _service.ReactivarAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id}/aprobar")]
    public async Task<IActionResult> Aprobar(string id, CancellationToken ct)
    {
        var error = await _service.AprobarRegistroAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id}/rechazar")]
    public async Task<IActionResult> Rechazar(string id, CancellationToken ct)
    {
        var error = await _service.RechazarRegistroAsync(id, ct);
        return error is null ? Ok() : BadRequest(new { error });
    }

    [HttpPost("{id}/reenviar-invitacion")]
    public async Task<IActionResult> ReenviarInvitacion(string id, CancellationToken ct)
    {
        var (token, error) = await _service.ReenviarInvitacionAsync(id, ct);
        if (token is null) return BadRequest(new { error });

        var (usuario, _, _) = await _service.ObtenerAsync(id, ct);
        return Ok(new InvitacionResponse
        {
            Token = token,
            Email = usuario!.Email!,
            NombreCompleto = usuario.NombreCompleto
        });
    }

    [HttpPost("{id}/enviar-recuperacion")]
    public async Task<IActionResult> EnviarRecuperacion(string id, CancellationToken ct)
    {
        var (token, error) = await _service.EnviarRecuperacionAsync(id, ct);
        if (token is null) return BadRequest(new { error });

        var (usuario, _, _) = await _service.ObtenerAsync(id, ct);
        return Ok(new InvitacionResponse
        {
            Token = token,
            Email = usuario!.Email!,
            NombreCompleto = usuario.NombreCompleto
        });
    }

    private static UsuarioDto MapListado(UsuarioListadoDto d) => new()
    {
        Id = d.Usuario.Id,
        NombreCompleto = d.Usuario.NombreCompleto,
        Email = d.Usuario.Email ?? string.Empty,
        Estado = (int)d.Usuario.Estado,
        Rol = d.Rol,
        Companias = d.Companias
    };

    private static UsuarioDto MapDetalle(ApplicationUser usuario, string? rol, List<int> companiaIds) => new()
    {
        Id = usuario.Id,
        NombreCompleto = usuario.NombreCompleto,
        Email = usuario.Email ?? string.Empty,
        Estado = (int)usuario.Estado,
        Rol = rol,
        CompaniaIds = companiaIds
    };

    private static UsuarioAdminInput MapInput(UsuarioRequest r) => new()
    {
        NombreCompleto = r.NombreCompleto,
        Email = r.Email,
        Rol = r.Rol,
        CompaniaIds = r.CompaniaIds
    };
}
