using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProyectoTCU.Backend.Models.Enums;

namespace ProyectoTCU.Frontend.Models.ViewModels;

public class PublicacionFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "El título debe tener entre 5 y 200 caracteres.")]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "El resumen no puede superar los 500 caracteres.")]
    [Display(Name = "Resumen")]
    public string? Resumen { get; set; }

    [Display(Name = "Contenido")]
    public string? Contenido { get; set; }

    [Required(ErrorMessage = "Selecciona una categoría.")]
    [Display(Name = "Categoría")]
    public int? CategoriaId { get; set; }

    [Required(ErrorMessage = "Selecciona un nivel.")]
    [Display(Name = "Nivel")]
    public int? NivelAcademicoId { get; set; }

    [Display(Name = "Estado")]
    public EstadoPublicacion Estado { get; set; } = EstadoPublicacion.Borrador;

    /// <summary>Solo el Administrador puede fijar el estado directamente;
    /// los demás roles usan el flujo editorial (enviar → aprobar/rechazar).</summary>
    public bool PuedeElegirEstado { get; set; }

    [Display(Name = "Destacar en portada")]
    public bool Destacada { get; set; }

    [Required(ErrorMessage = "Selecciona la compañía dueña de la publicación.")]
    [Display(Name = "Compañía")]
    public int? CompaniaId { get; set; }

    /// <summary>Nombre de la compañía (solo lectura en edición; la compañía no cambia).</summary>
    public string? CompaniaNombre { get; set; }

    // --- Archivos opcionales ---
    [Display(Name = "Imagen de portada")]
    public IFormFile? Portada { get; set; }
    public bool QuitarPortada { get; set; }
    /// <summary>True si la publicación ya tiene portada (para mostrarla en edición).</summary>
    public bool TienePortada { get; set; }

    [Display(Name = "Documento PDF")]
    public IFormFile? Pdf { get; set; }
    public bool QuitarPdf { get; set; }
    /// <summary>Nombre del PDF actual (para mostrarlo en edición).</summary>
    public string? PdfNombreActual { get; set; }

    // Opciones para los desplegables (las llena el controlador).
    public IEnumerable<SelectListItem> CategoriasDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> NivelesDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> CompaniasDisponibles { get; set; } = Enumerable.Empty<SelectListItem>();
}
