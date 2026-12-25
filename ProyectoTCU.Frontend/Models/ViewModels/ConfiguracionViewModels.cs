using ProyectoTCU.Backend.Models.Entities;
using ProyectoTCU.Backend.Services;

namespace ProyectoTCU.Frontend.Models.ViewModels;

/// <summary>Datos del panel de Configuración Institucional.</summary>
public class ConfiguracionIndexViewModel
{
    /// <summary>Todas las claves (para mostrar la estructura completa y escalable).</summary>
    public IReadOnlyList<ConfiguracionInstitucional> Todas { get; set; } = Array.Empty<ConfiguracionInstitucional>();

    // --- Logo ---
    public bool TieneLogo { get; set; }
    public DateTime? LogoFecha { get; set; }
    public string? LogoUsuario { get; set; }

    // --- Colores ---
    public string ColorPrimario { get; set; } = TemaPorDefecto.ColorPrimario;
    public string ColorSecundario { get; set; } = TemaPorDefecto.ColorSecundario;
}
