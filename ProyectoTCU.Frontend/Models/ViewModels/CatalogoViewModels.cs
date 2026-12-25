using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class CategoriaFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(40)]
    [RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Usa una clase de Bootstrap Icons (p. ej. bi-calculator).")]
    [Display(Name = "Icono (Bootstrap Icons)")]
    public string? Icono { get; set; }

    [Required]
    [Display(Name = "Color del badge")]
    public string Color { get; set; } = "azul";

    [Display(Name = "Activa")]
    public bool Activa { get; set; } = true;
}

public class NivelFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Selecciona el grupo académico.")]
    [Display(Name = "Grupo académico")]
    public int? GrupoAcademicoId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Range(0, 999, ErrorMessage = "El orden debe estar entre 0 y 999.")]
    [Display(Name = "Orden")]
    public int Orden { get; set; }

    [Display(Name = "Activo")]
    public bool Activo { get; set; } = true;

    public IEnumerable<SelectListItem> GruposDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
}
