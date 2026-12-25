namespace ProyectoTCU.Backend.Models.Enums;

/// <summary>
/// Tipo de dato de un valor de configuración institucional. Permite al panel
/// renderizar el control adecuado (texto, color, SVG, etc.) de forma genérica
/// y escalable a medida que se agreguen nuevas configuraciones.
/// </summary>
public enum TipoConfiguracion
{
    Texto = 0,
    TextoLargo = 1,
    Color = 2,
    Svg = 3,
    Imagen = 4,
    Email = 5,
    Telefono = 6,
    Url = 7,
    Json = 8,
    Booleano = 9
}
