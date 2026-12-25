namespace ProyectoTCU.Contracts.Dtos;

/// <summary>
/// Registro de la bitácora de auditoría expuesto por la API (solo lectura, Fase 9).
/// Refleja la entidad `RegistroAuditoria` sin acoplar `Contracts` al dominio.
/// </summary>
public class AuditoriaDto
{
    public long Id { get; set; }
    public DateTime Fecha { get; set; }
    public string? UsuarioNombre { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }
    public string? Detalle { get; set; }
    public string? DireccionIp { get; set; }
}
