using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Identity;
using ProyectoTCU.Backend.Repositories;

namespace ProyectoTCU.Backend.Services;

public class CompaniaService : ICompaniaService
{
    private readonly ICompaniaRepository _repo;
    private readonly IAuditoriaService _auditoria;
    private readonly IUsuarioActual _usuarioActual;

    public CompaniaService(ICompaniaRepository repo, IAuditoriaService auditoria, IUsuarioActual usuarioActual)
    {
        _repo = repo;
        _auditoria = auditoria;
        _usuarioActual = usuarioActual;
    }

    public Task<IReadOnlyList<Compania>> ListarAsync(CancellationToken ct = default) =>
        _repo.ListarAsync(ct);

    public async Task<IReadOnlyList<Compania>> ListarVisiblesAsync(CancellationToken ct = default)
    {
        var todas = await _repo.ListarAsync(ct);
        if (_usuarioActual.EsAdministrador) return todas;

        var ids = _usuarioActual.CompaniaIds;
        return todas.Where(c => ids.Contains(c.Id)).ToList();
    }

    public Task<Compania?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _repo.GetByIdAsync(id, ct);

    public async Task<(int Id, string? Error)> CrearAsync(CompaniaInput input, CancellationToken ct = default)
    {
        var codigo = input.Codigo.Trim().ToUpperInvariant();
        if (await _repo.CodigoExisteAsync(codigo, null, ct))
        {
            return (0, $"Ya existe una compañía con el código «{codigo}».");
        }

        var compania = new Compania
        {
            Nombre = input.Nombre.Trim(),
            Codigo = codigo,
            Descripcion = input.Descripcion?.Trim(),
            Activa = input.Activa
        };

        await _repo.AddAsync(compania, ct);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Crear", "Compania", compania.Id.ToString(),
            $"Se creó la compañía «{compania.Nombre}» ({compania.Codigo}).", ct);

        return (compania.Id, null);
    }

    public async Task<string?> ActualizarAsync(int id, CompaniaInput input, CancellationToken ct = default)
    {
        var compania = await _repo.GetByIdAsync(id, ct);
        if (compania is null) return "La compañía no existe.";

        var codigo = input.Codigo.Trim().ToUpperInvariant();
        if (await _repo.CodigoExisteAsync(codigo, id, ct))
        {
            return $"Ya existe otra compañía con el código «{codigo}».";
        }

        compania.Nombre = input.Nombre.Trim();
        compania.Codigo = codigo;
        compania.Descripcion = input.Descripcion?.Trim();
        compania.Activa = input.Activa;

        _repo.Update(compania);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Actualizar", "Compania", id.ToString(),
            $"Se actualizó la compañía «{compania.Nombre}» ({compania.Codigo}).", ct);

        return null;
    }

    public async Task<string?> DesactivarAsync(int id, CancellationToken ct = default)
    {
        var compania = await _repo.GetByIdAsync(id, ct);
        if (compania is null) return "La compañía no existe.";
        if (!compania.Activa) return "La compañía ya está inactiva.";

        compania.Activa = false;
        _repo.Update(compania);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Desactivar", "Compania", id.ToString(),
            $"Se desactivó la compañía «{compania.Nombre}» ({compania.Codigo}).", ct);

        return null;
    }

    public async Task<string?> ReactivarAsync(int id, CancellationToken ct = default)
    {
        var compania = await _repo.GetByIdAsync(id, ct);
        if (compania is null) return "La compañía no existe.";
        if (compania.Activa) return "La compañía ya está activa.";

        compania.Activa = true;
        _repo.Update(compania);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Reactivar", "Compania", id.ToString(),
            $"Se reactivó la compañía «{compania.Nombre}» ({compania.Codigo}).", ct);

        return null;
    }

    public Task<IReadOnlyList<UsuarioCompania>> ObtenerMiembrosAsync(int companiaId, CancellationToken ct = default) =>
        _repo.GetMiembrosAsync(companiaId, ct);

    public Task<IReadOnlyList<ApplicationUser>> ObtenerUsuariosDisponiblesAsync(int companiaId, CancellationToken ct = default) =>
        _repo.GetUsuariosNoAsignadosAsync(companiaId, ct);

    public async Task<string?> AsignarUsuarioAsync(int companiaId, string usuarioId, CancellationToken ct = default)
    {
        if (await _repo.EstaAsignadoAsync(companiaId, usuarioId, ct))
        {
            return "El usuario ya está asignado a esta compañía.";
        }

        await _repo.AddMiembroAsync(new UsuarioCompania
        {
            CompaniaId = companiaId,
            UsuarioId = usuarioId
        }, ct);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("AsignarUsuario", "Compania", companiaId.ToString(),
            $"Se asignó el usuario {usuarioId} a la compañía {companiaId}.", ct);

        return null;
    }

    public async Task<string?> QuitarUsuarioAsync(int companiaId, string usuarioId, CancellationToken ct = default)
    {
        var asignacion = await _repo.GetMiembroAsync(companiaId, usuarioId, ct);
        if (asignacion is null) return "El usuario no está asignado a esta compañía.";

        _repo.RemoveMiembro(asignacion);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("QuitarUsuario", "Compania", companiaId.ToString(),
            $"Se quitó el usuario {usuarioId} de la compañía {companiaId}.", ct);

        return null;
    }
}
