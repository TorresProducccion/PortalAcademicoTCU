using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Models.Entities;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class CompaniaMiembrosViewModel
{
    public Compania Compania { get; set; } = null!;
    public IReadOnlyList<UsuarioCompania> Miembros { get; set; } = Array.Empty<UsuarioCompania>();
    public IEnumerable<SelectListItem> UsuariosDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public string? UsuarioIdSeleccionado { get; set; }
}
