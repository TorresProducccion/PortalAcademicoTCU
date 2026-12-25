namespace ProyectoTCU.Contracts.Dtos;

/// <summary>Entrada del historial editorial de una publicación (respuesta).</summary>
public class RevisionDto
{
    /// <summary>Valor entero de AccionRevision (0 Enviada, 1 Aprobada, 2 Rechazada).</summary>
    public int Accion { get; set; }
    /// <summary>Valor entero de EstadoPublicacion (estado anterior).</summary>
    public int EstadoAnterior { get; set; }
    /// <summary>Valor entero de EstadoPublicacion (estado nuevo).</summary>
    public int EstadoNuevo { get; set; }
    public string? Motivo { get; set; }
    public DateTime Fecha { get; set; }
    public string? RevisorNombre { get; set; }
}
