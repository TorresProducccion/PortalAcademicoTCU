using System.Net.Http.Headers;

namespace ProyectoTCU.Frontend.Servicios.Api;

/// <summary>
/// Adjunta a cada llamada saliente a la API un JWT acuñado a partir del usuario
/// autenticado por cookie (BFF). Si no hay usuario autenticado, no agrega token.
/// </summary>
public class JwtBearerDelegatingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _accessor;
    private readonly IEmisorJwt _emisor;

    public JwtBearerDelegatingHandler(IHttpContextAccessor accessor, IEmisorJwt emisor)
    {
        _accessor = accessor;
        _emisor = emisor;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var usuario = _accessor.HttpContext?.User;
        if (usuario?.Identity?.IsAuthenticated == true)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _emisor.Emitir(usuario));
        }

        return base.SendAsync(request, cancellationToken);
    }
}
