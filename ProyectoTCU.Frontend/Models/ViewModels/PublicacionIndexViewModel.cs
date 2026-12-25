using ProyectoTCU.Backend.Common;
using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class PublicacionIndexViewModel
{
    public PagedResult<Publicacion> Resultado { get; set; } = new();
    public string? Buscar { get; set; }
    public EstadoPublicacion? Estado { get; set; }
}
