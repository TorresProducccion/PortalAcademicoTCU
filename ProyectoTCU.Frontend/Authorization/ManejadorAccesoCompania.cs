using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ProyectoTCU.Backend.Identity;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Frontend.Authorization;

/// <summary>
/// Evalúa el acceso a un recurso de una compañía:
/// - El Administrador (global) siempre tiene acceso.
/// - **Acceso al contenido (Publicación/Recurso): por COMPAÑÍA ACTUAL.** Cualquier no-admin
///   solo accede si posee el claim "compania_id" de la compañía del contenido. Si pierde el
///   acceso a esa compañía, deja de poder verlo/editarlo/eliminarlo (la compañía de origen
///   se conserva en los datos, pero el acceso depende de la membresía vigente).
/// - **Tutor (sin rol de coordinación):** además de la compañía actual, solo accede a lo
///   PROPIO (publicaciones que creó / recursos que subió). El contenido ajeno le queda vedado.
/// - **Coordinador:** a todo el contenido de sus compañías actuales.
/// - **Asignación de compañía** (recurso = <see cref="Compania"/> o int): por compañía actual
///   — se usa al crear/asignar, para que un no-admin solo elija compañías suyas.
/// - Un recurso sin compañía identificable solo es accesible para el Administrador.
/// El recurso puede ser una <see cref="Publicacion"/>, un <see cref="Recurso"/>,
/// una <see cref="Compania"/> o un int (CompaniaId).
/// </summary>
public class ManejadorAccesoCompania : AuthorizationHandler<RequisitoAccesoCompania>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, RequisitoAccesoCompania requisito)
    {
        if (context.User.IsInRole("Administrador"))
        {
            context.Succeed(requisito);
            return Task.CompletedTask;
        }

        // Compañía del recurso evaluado (contenido, compañía o int de asignación).
        int? companiaId = context.Resource switch
        {
            Publicacion p => p.CompaniaId,
            Recurso r => r.CompaniaId,
            Compania c => c.Id,
            int id => id,
            _ => null
        };

        if (companiaId is null)
        {
            return Task.CompletedTask;
        }

        // Regla base: el usuario debe tener la compañía del recurso entre sus compañías
        // ACTUALES (claims "compania_id"). Sin membresía vigente no hay acceso.
        var tieneCompania = context.User
            .FindAll(FabricaClaimsCompania.ClaimCompaniaId)
            .Any(claim => claim.Value == companiaId.Value.ToString());

        if (!tieneCompania)
        {
            return Task.CompletedTask;
        }

        // Para contenido, el Tutor puro además solo accede a lo propio.
        var esTutorPuro = context.User.IsInRole("Tutor") && !context.User.IsInRole("Coordinador");
        if (esTutorPuro && context.Resource is Publicacion or Recurso)
        {
            string? propietarioId = context.Resource switch
            {
                Publicacion p => p.AutorId,
                Recurso r => r.SubidoPorId,
                _ => null
            };

            var usuarioId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (propietarioId is null || propietarioId != usuarioId)
            {
                return Task.CompletedTask;
            }
        }

        context.Succeed(requisito);
        return Task.CompletedTask;
    }
}
