using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Repositories;

namespace ProyectoTCU.Backend.Services;

public class PublicacionService : IPublicacionService
{
    private readonly IPublicacionRepository _repo;
    private readonly IAuditoriaService _auditoria;
    private readonly IAlmacenArchivos _almacen;
    private readonly IUsuarioActual _usuarioActual;

    public PublicacionService(IPublicacionRepository repo, IAuditoriaService auditoria, IAlmacenArchivos almacen, IUsuarioActual usuarioActual)
    {
        _repo = repo;
        _auditoria = auditoria;
        _almacen = almacen;
        _usuarioActual = usuarioActual;
    }

    public async Task<PagedResult<Publicacion>> ListarAsync(
        string? buscar, EstadoPublicacion? estado, IReadOnlyCollection<int>? companiaIds, string? autorId,
        int page, int pageSize, bool incluirEliminadas = false, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var (items, total) = await _repo.GetPagedAsync(buscar, estado, companiaIds, autorId, page, pageSize, incluirEliminadas, ct);
        return new PagedResult<Publicacion>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public Task<Publicacion?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _repo.GetByIdAsync(id, ct: ct);

    public Task<int> ContarAsync(CancellationToken ct = default) => _repo.CountAsync(ct);

    public async Task<int> CrearAsync(PublicacionInput input, CancellationToken ct = default)
    {
        var publicacion = new Publicacion
        {
            Titulo = input.Titulo.Trim(),
            Resumen = input.Resumen?.Trim(),
            Contenido = input.Contenido,
            CategoriaId = input.CategoriaId,
            NivelAcademicoId = input.NivelAcademicoId,
            Estado = input.Estado,
            Destacada = input.Destacada,
            AutorId = input.AutorId,
            CompaniaId = input.CompaniaId,
            FechaCreacion = DateTime.UtcNow,
            Slug = await GenerarSlugUnicoAsync(input.Titulo, null, ct)
        };

        if (input.Estado == EstadoPublicacion.Publicado)
        {
            publicacion.FechaPublicacion = DateTime.UtcNow;
        }

        if (input.PortadaContenido is not null)
        {
            publicacion.PortadaArchivo = await _almacen.GuardarAsync(
                input.PortadaContenido, input.PortadaExtension ?? ".jpg", ct);
        }
        if (input.PdfContenido is not null)
        {
            publicacion.PdfArchivo = await _almacen.GuardarAsync(input.PdfContenido, ".pdf", ct);
            publicacion.PdfNombreOriginal = input.PdfNombreOriginal;
        }

        await _repo.AddAsync(publicacion, ct);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Crear", "Publicacion", publicacion.Id.ToString(),
            $"Se creó la publicación «{publicacion.Titulo}» (estado: {publicacion.Estado}).", ct);

        return publicacion.Id;
    }

    public async Task<bool> ActualizarAsync(int id, PublicacionInput input, CancellationToken ct = default)
    {
        var publicacion = await _repo.GetByIdAsync(id, ct: ct);
        if (publicacion is null) return false;

        // Regenerar el slug solo si cambió el título.
        if (!string.Equals(publicacion.Titulo, input.Titulo.Trim(), StringComparison.Ordinal))
        {
            publicacion.Slug = await GenerarSlugUnicoAsync(input.Titulo, id, ct);
        }

        publicacion.Titulo = input.Titulo.Trim();
        publicacion.Resumen = input.Resumen?.Trim();
        publicacion.Contenido = input.Contenido;
        publicacion.CategoriaId = input.CategoriaId;
        publicacion.NivelAcademicoId = input.NivelAcademicoId;
        publicacion.Estado = input.Estado;
        publicacion.Destacada = input.Destacada;
        // La compañía NO se modifica al editar: se conserva la de creación (historial).
        publicacion.FechaActualizacion = DateTime.UtcNow;

        // Al publicar por primera vez, registrar la fecha de publicación.
        if (input.Estado == EstadoPublicacion.Publicado && publicacion.FechaPublicacion is null)
        {
            publicacion.FechaPublicacion = DateTime.UtcNow;
        }

        // --- Portada: quitar / reemplazar / conservar ---
        if (input.QuitarPortada)
        {
            if (publicacion.PortadaArchivo is not null) _almacen.Eliminar(publicacion.PortadaArchivo);
            publicacion.PortadaArchivo = null;
        }
        else if (input.PortadaContenido is not null)
        {
            if (publicacion.PortadaArchivo is not null) _almacen.Eliminar(publicacion.PortadaArchivo);
            publicacion.PortadaArchivo = await _almacen.GuardarAsync(
                input.PortadaContenido, input.PortadaExtension ?? ".jpg", ct);
        }

        // --- PDF: quitar / reemplazar / conservar ---
        if (input.QuitarPdf)
        {
            if (publicacion.PdfArchivo is not null) _almacen.Eliminar(publicacion.PdfArchivo);
            publicacion.PdfArchivo = null;
            publicacion.PdfNombreOriginal = null;
        }
        else if (input.PdfContenido is not null)
        {
            if (publicacion.PdfArchivo is not null) _almacen.Eliminar(publicacion.PdfArchivo);
            publicacion.PdfArchivo = await _almacen.GuardarAsync(input.PdfContenido, ".pdf", ct);
            publicacion.PdfNombreOriginal = input.PdfNombreOriginal;
        }

        _repo.Update(publicacion);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Actualizar", "Publicacion", id.ToString(),
            $"Se actualizó la publicación «{publicacion.Titulo}» (estado: {publicacion.Estado}).", ct);

        return true;
    }

    public async Task<bool> EliminarAsync(int id, CancellationToken ct = default)
    {
        var publicacion = await _repo.GetByIdAsync(id, ct: ct);
        if (publicacion is null) return false;

        // Borrado LÓGICO (papelera): se conservan la fila y los archivos. La publicación
        // desaparece del portal y del panel de Tutor/Coordinador (filtro global); el Admin
        // la sigue viendo para restaurarla o eliminarla definitivamente.
        publicacion.Eliminada = true;
        publicacion.FechaEliminacion = DateTime.UtcNow;
        publicacion.EliminadaPorId = _usuarioActual.UsuarioId;
        _repo.Update(publicacion);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Eliminar", "Publicacion", id.ToString(),
            $"Se envió a la papelera la publicación «{publicacion.Titulo}» (borrado lógico).", ct);

        return true;
    }

    public async Task<bool> RestaurarAsync(int id, CancellationToken ct = default)
    {
        var publicacion = await _repo.GetByIdAsync(id, incluirEliminadas: true, ct: ct);
        if (publicacion is null || !publicacion.Eliminada) return false;

        publicacion.Eliminada = false;
        publicacion.FechaEliminacion = null;
        publicacion.EliminadaPorId = null;
        _repo.Update(publicacion);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("Restaurar", "Publicacion", id.ToString(),
            $"Se restauró desde la papelera la publicación «{publicacion.Titulo}».", ct);

        return true;
    }

    public async Task<bool> EliminarDefinitivoAsync(int id, CancellationToken ct = default)
    {
        var publicacion = await _repo.GetByIdAsync(id, incluirEliminadas: true, ct: ct);
        if (publicacion is null) return false;

        // Eliminación FÍSICA: aquí sí se limpian los archivos del disco. Los comentarios y
        // revisiones se borran por cascada (config del DbContext); los recursos quedan sin
        // publicación asociada (SetNull).
        if (publicacion.PortadaArchivo is not null) _almacen.Eliminar(publicacion.PortadaArchivo);
        if (publicacion.PdfArchivo is not null) _almacen.Eliminar(publicacion.PdfArchivo);

        _repo.Remove(publicacion);
        await _repo.SaveChangesAsync(ct);

        await _auditoria.RegistrarAsync("EliminarDefinitivo", "Publicacion", id.ToString(),
            $"Se eliminó definitivamente la publicación «{publicacion.Titulo}».", ct);

        return true;
    }

    private async Task<string> GenerarSlugUnicoAsync(string titulo, int? excludeId, CancellationToken ct)
    {
        var baseSlug = Slugify(titulo);
        if (string.IsNullOrEmpty(baseSlug)) baseSlug = "publicacion";

        var slug = baseSlug;
        var sufijo = 2;
        while (await _repo.SlugExistsAsync(slug, excludeId, ct))
        {
            slug = $"{baseSlug}-{sufijo}";
            sufijo++;
        }
        return slug;
    }

    private static string Slugify(string texto)
    {
        var normalizado = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder();
        foreach (var c in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        var slug = sb.ToString().Normalize(NormalizationForm.FormC);
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"[\s-]+", "-").Trim('-');
        return slug;
    }
}
