using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class RecursoFormViewModel
{
    /// <summary>0 al crear; id del recurso al editar.</summary>
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 200 caracteres.")]
    [Display(Name = "Nombre del recurso")]
    public string Nombre { get; set; } = string.Empty;

    // Obligatorio al crear (se valida en el controlador), opcional al editar (reemplazo).
    [Display(Name = "Archivo (PDF)")]
    public IFormFile? Archivo { get; set; }

    /// <summary>Nombre del archivo actual, solo para mostrarlo al editar.</summary>
    public string? NombreArchivoActual { get; set; }

    [Required(ErrorMessage = "Selecciona la compañía dueña del recurso.")]
    [Display(Name = "Compañía")]
    public int? CompaniaId { get; set; }

    /// <summary>Nombre de la compañía (solo lectura en edición; la compañía no cambia).</summary>
    public string? CompaniaNombre { get; set; }

    [Display(Name = "Categoría")]
    public int? CategoriaId { get; set; }

    [Display(Name = "Nivel")]
    public int? NivelAcademicoId { get; set; }

    [Display(Name = "Asociar a publicación (opcional)")]
    public int? PublicacionId { get; set; }

    public IEnumerable<SelectListItem> CompaniasDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> CategoriasDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> NivelesDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> PublicacionesDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
}
