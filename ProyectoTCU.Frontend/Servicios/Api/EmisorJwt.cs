using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ProyectoTCU.Backend.Identity;
using ProyectoTCU.Contracts.Configuracion;

namespace ProyectoTCU.Frontend.Servicios.Api;

/// <summary>
/// Emite un JWT corto a partir del usuario autenticado por cookie, para que el MVC
/// (BFF) llame a la API en nombre del usuario. La clave/Issuer/Audience son las mismas
/// que valida la API (D3). NO hay endpoint /auth/token: el token se acuña en proceso.
/// </summary>
public interface IEmisorJwt
{
    string Emitir(ClaimsPrincipal usuario);
}

public class EmisorJwt : IEmisorJwt
{
    private readonly JwtOptions _jwt;

    public EmisorJwt(IOptions<JwtOptions> jwt) => _jwt = jwt.Value;

    public string Emitir(ClaimsPrincipal usuario)
    {
        var handler = new JwtSecurityTokenHandler();
        handler.OutboundClaimTypeMap.Clear(); // escribir los tipos de claim tal cual (sin remapear)

        // Copiamos solo los claims que la API necesita (identidad, rol, compañía, nombre).
        var claims = usuario.Claims
            .Where(c => c.Type is ClaimTypes.NameIdentifier or ClaimTypes.Role
                        or FabricaClaimsCompania.ClaimCompaniaId
                        or FabricaClaimsCompania.ClaimNombreCompleto)
            .ToList();

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credenciales);

        return handler.WriteToken(token);
    }
}
