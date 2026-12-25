using ProyectoTCU.Backend.Models.Enums;
using ProyectoTCU.Backend.Models.Identity;

namespace ProyectoTCU.Backend.Models.Entities;

/// <summary>
/// Configuración general del sistema en formato clave-valor. Estructura flexible
/// y escalable: nuevas opciones (nombre, logo, colores, favicon, contacto, redes,
/// mensajes…) se agregan como filas, sin cambios de esquema. Cada fila registra
/// quién y cuándo la modificó.
/// </summary>
public class ConfiguracionInstitucional
{
    public int Id { get; set; }

    /// <summary>Identificador único y estable (p. ej. "Tema.ColorPrimario").</summary>
    public string Clave { get; set; } = string.Empty;

    /// <summary>Valor actual; null = sin definir (se usa el valor por defecto).</summary>
    public string? Valor { get; set; }

    /// <summary>Tipo de dato, para renderizar el control en el panel.</summary>
    public TipoConfiguracion Tipo { get; set; } = TipoConfiguracion.Texto;

    /// <summary>Agrupación para el panel ("Identidad", "Colores", "Contacto"…).</summary>
    public string Grupo { get; set; } = "General";

    /// <summary>Etiqueta visible en el panel.</summary>
    public string Etiqueta { get; set; } = string.Empty;

    /// <summary>Ayuda/descripción para el administrador.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Orden de aparición dentro de su grupo.</summary>
    public int Orden { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    public string? ActualizadoPorId { get; set; }
    public ApplicationUser? ActualizadoPor { get; set; }
}
