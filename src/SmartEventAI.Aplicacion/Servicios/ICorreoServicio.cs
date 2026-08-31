using System.Threading;
using System.Threading.Tasks;

namespace SmartEventAI.Aplicacion.Servicios
{
    public record EnvioCorreoResultado(bool Exitoso, string Mensaje);

    /// <summary>
    /// Puerto hacia el envío de correo. La implementación real (MailKit)
    /// vive en Integraciones/Correo. La capa de presentación solo conoce
    /// esta interfaz.
    /// </summary>
    public interface ICorreoServicio
    {
        /// <summary>
        /// Envía el correo de confirmación o cancelación para una reserva y
        /// registra el intento (éxito o error) en com.CorreoEnviado. Es
        /// idempotente a nivel de UI: si ya existe un registro 'ENVIADO'
        /// para esta reserva, el llamador puede decidir no reintentar.
        /// </summary>
        Task<EnvioCorreoResultado> EnviarNotificacionReservaAsync(
            int idReserva, string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken);
    }
}
