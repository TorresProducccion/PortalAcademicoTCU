namespace ProyectoTCU.Contracts.Requests;

/// <summary>
/// Datos para resolver una publicación en el flujo editorial (aprobar/rechazar). El MVC
/// arma `UrlDetalle` (enlace al detalle, ruta del MVC) para el correo al autor; `Motivo`
/// es obligatorio al rechazar.
/// </summary>
public class ResolucionRequest
{
    public string? Motivo { get; set; }
    public string? UrlDetalle { get; set; }
}
