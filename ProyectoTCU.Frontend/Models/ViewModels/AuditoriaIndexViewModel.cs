using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class AuditoriaIndexViewModel
{
    public PagedResult<RegistroAuditoria> Resultado { get; set; } = new();
    public string? Buscar { get; set; }
}
