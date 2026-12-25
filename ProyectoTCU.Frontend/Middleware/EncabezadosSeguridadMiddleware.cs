namespace ProyectoTCU.Frontend.Middleware;

/// <summary>
/// Agrega encabezados de seguridad HTTP a todas las respuestas (defensa en profundidad,
/// OWASP Secure Headers). No rompe los recursos actuales (CDN + scripts inline): el CSP
/// es permisivo a propósito (bloquea plugins, base-uri y framing, pero permite https/inline).
/// Endurecer el CSP a futuro requiere mover los scripts inline a archivos y usar nonces.
/// </summary>
public class EncabezadosSeguridadMiddleware
{
    private readonly RequestDelegate _next;

    public EncabezadosSeguridadMiddleware(RequestDelegate next) => _next = next;

    public Task Invoke(HttpContext context)
    {
        var h = context.Response.Headers;

        // Evita el MIME-sniffing (cubre imágenes/PDF servidos por controlador).
        h["X-Content-Type-Options"] = "nosniff";
        // Anti-clickjacking (complementa frame-ancestors del CSP).
        h["X-Frame-Options"] = "DENY";
        // No filtrar la URL completa como referer a terceros.
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        // Desactiva APIs sensibles del navegador que la app no usa.
        h["Permissions-Policy"] = "geolocation=(), camera=(), microphone=(), payment=()";
        // CSP base no rompedor: bloquea plugins/embedding y restringe base-uri, dejando
        // https + inline (CDN de Bootstrap/DataTables/Fuentes y los scripts inline actuales).
        h["Content-Security-Policy"] =
            "default-src 'self' https: data: 'unsafe-inline' 'unsafe-eval'; " +
            "object-src 'none'; base-uri 'self'; frame-ancestors 'none'";

        return _next(context);
    }
}

public static class EncabezadosSeguridadExtensions
{
    public static IApplicationBuilder UseEncabezadosSeguridad(this IApplicationBuilder app)
        => app.UseMiddleware<EncabezadosSeguridadMiddleware>();
}
