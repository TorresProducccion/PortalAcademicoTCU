namespace ProyectoTCU.Backend.Models.Enums;

/// <summary>
/// Estado del ciclo de vida de una cuenta de usuario.
/// </summary>
public enum EstadoCuenta
{
    /// <summary>Cuenta creada por el Admin; el usuario aún no estableció su contraseña.</summary>
    PendienteActivacion = 0,
    Activo = 1,
    Inactivo = 2,
    /// <summary>Auto-registro público a la espera de aprobación del Administrador.</summary>
    PendienteAprobacion = 3,
    /// <summary>Solicitud de registro rechazada por el Administrador.</summary>
    Rechazado = 4
}
