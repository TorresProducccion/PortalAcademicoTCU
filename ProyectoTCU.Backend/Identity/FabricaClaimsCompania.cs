using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProyectoTCU.Backend.Data;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Identity;

/// <summary>
/// Agrega claims de negocio al iniciar sesión: el nombre completo y un claim
/// "compania_id" por cada compañía asignada al usuario. Las policies de acceso
/// por compañía se evalúan contra estos claims.
/// Nota: si el administrador reasigna compañías, el usuario debe volver a
/// iniciar sesión para refrescar sus claims.
/// </summary>
public class FabricaClaimsCompania : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
{
    public const string ClaimCompaniaId = "compania_id";
    public const string ClaimNombreCompleto = "nombre_completo";

    private readonly ApplicationDbContext _db;

    public FabricaClaimsCompania(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IOptions<IdentityOptions> options,
        ApplicationDbContext db)
        : base(userManager, roleManager, options)
    {
        _db = db;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(ClaimNombreCompleto, user.NombreCompleto));

        var companiaIds = await _db.UsuarioCompanias
            .Where(uc => uc.UsuarioId == user.Id)
            .Select(uc => uc.CompaniaId)
            .ToListAsync();

        foreach (var id in companiaIds)
        {
            identity.AddClaim(new Claim(ClaimCompaniaId, id.ToString()));
        }

        return identity;
    }
}
