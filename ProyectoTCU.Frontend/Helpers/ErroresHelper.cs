using System.Data.Common;
using ProyectoTCU.Frontend.Models;

namespace ProyectoTCU.Frontend.Helpers;

/// <summary>
/// Utilidades reutilizables para clasificar errores y generar mensajes amigables para el
/// usuario (sin exponer detalles técnicos). Lo consumen el manejador global de excepciones
/// (<c>HomeController.Error</c>) y el de códigos HTTP (<c>ErrorController.HttpStatus</c>),
/// evitando duplicar la lógica.
/// </summary>
public static class ErroresHelper
{
    /// <summary>Recorre la cadena de InnerException (incluida la excepción raíz).</summary>
    public static IEnumerable<Exception> Recorrer(Exception? ex)
    {
        for (var actual = ex; actual is not null; actual = actual.InnerException)
        {
            yield return actual;
        }
    }

    /// <summary>
    /// Clasifica una excepción no controlada: API caída (HttpRequestException/SocketException),
    /// BD caída (DbException o excepción de EF Core) o general.
    /// </summary>
    public static TipoError ClasificarExcepcion(Exception? ex)
    {
        var cadena = Recorrer(ex).ToList();

        if (cadena.Any(e => e is HttpRequestException || e is System.Net.Sockets.SocketException))
        {
            return TipoError.Api;
        }

        if (cadena.Any(e => e is DbException ||
                (e.GetType().Namespace?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ?? false)))
        {
            return TipoError.BaseDatos;
        }

        return TipoError.General;
    }

    /// <summary>Título/mensaje/icono amigables según el tipo de excepción.</summary>
    public static (string Titulo, string Mensaje, string Icono) ContenidoPorTipo(TipoError tipo) => tipo switch
    {
        TipoError.Api => (
            "Servicio temporalmente no disponible",
            "No pudimos comunicarnos con el servicio de la aplicación. Por favor, inténtalo de nuevo en unos minutos.",
            "bi-plug-fill"),
        TipoError.BaseDatos => (
            "Servicio temporalmente no disponible",
            "En este momento no podemos acceder a la información. Por favor, inténtalo de nuevo en unos minutos.",
            "bi-database-exclamation"),
        _ => (
            "Algo salió mal",
            "Ocurrió un error inesperado. Si el problema persiste, contacta al administrador.",
            "bi-exclamation-triangle-fill")
    };

    /// <summary>Título/mensaje/icono amigables según el código HTTP.</summary>
    public static (string Titulo, string Mensaje, string Icono) ContenidoPorCodigo(int codigo) => codigo switch
    {
        400 => (
            "Solicitud incorrecta",
            "La información enviada no es válida. Revisa los datos e inténtalo de nuevo.",
            "bi-exclamation-octagon-fill"),
        401 => (
            "Necesitas iniciar sesión",
            "Tu sesión no es válida o expiró. Inicia sesión para continuar.",
            "bi-person-lock"),
        403 => (
            "Acceso denegado",
            "No tienes permiso para acceder a esta sección. Si crees que es un error, contacta al administrador.",
            "bi-shield-lock-fill"),
        404 => (
            "Página no encontrada",
            "La página que buscas no existe, cambió de dirección o ya no está disponible.",
            "bi-compass-fill"),
        429 => (
            "Demasiadas solicitudes",
            "Hiciste muchas solicitudes en poco tiempo. Espera un momento e inténtalo de nuevo.",
            "bi-hourglass-split"),
        >= 500 => (
            "Algo salió mal",
            "Ocurrió un error inesperado de nuestro lado. Por favor, inténtalo de nuevo en unos minutos.",
            "bi-exclamation-triangle-fill"),
        _ => (
            "Algo salió mal",
            "Ocurrió un error inesperado. Por favor, inténtalo de nuevo.",
            "bi-exclamation-triangle-fill")
    };
}
