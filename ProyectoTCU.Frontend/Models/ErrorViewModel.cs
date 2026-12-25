namespace ProyectoTCU.Frontend.Models
{
    /// <summary>Clasificación del error para mostrar un mensaje amigable acorde.</summary>
    public enum TipoError
    {
        General,
        Api,
        BaseDatos
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        /// <summary>Tipo de error detectado (API caída, BD caída o general).</summary>
        public TipoError Tipo { get; set; } = TipoError.General;

        /// <summary>Código HTTP cuando el error viene de un status code (400/401/403/404/429/500…).</summary>
        public int? CodigoHttp { get; set; }

        /// <summary>Título amigable para el usuario (sin tecnicismos).</summary>
        public string Titulo { get; set; } = "Algo salió mal";

        /// <summary>Mensaje amigable para el usuario (sin detalles técnicos ni stack trace).</summary>
        public string Mensaje { get; set; } =
            "Ocurrió un error inesperado. Inténtalo de nuevo en unos minutos.";

        /// <summary>Icono de Bootstrap Icons (clase bi-*) para la página de error.</summary>
        public string Icono { get; set; } = "bi-exclamation-triangle-fill";
    }
}
