namespace ProyectoTCU.Frontend.Authorization;

/// <summary>Nombres de las policies de autorización del sistema.</summary>
public static class PoliticasAcceso
{
    /// <summary>Acceso al panel de gestión de contenido (Administrador, Coordinador o Tutor).</summary>
    public const string PanelGestion = "PanelGestion";

    /// <summary>
    /// Acceso a un recurso de una compañía: el Administrador pasa siempre;
    /// los demás roles solo si tienen un claim "compania_id" de esa compañía.
    /// Se evalúa por recurso (resource-based authorization).
    /// </summary>
    public const string AccesoCompania = "AccesoCompania";
}
