namespace ProyectoTCU.Backend.Services.Correo;

/// <summary>Canal de envío de correos del sistema.</summary>
public interface IServicioCorreo
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default);
}
