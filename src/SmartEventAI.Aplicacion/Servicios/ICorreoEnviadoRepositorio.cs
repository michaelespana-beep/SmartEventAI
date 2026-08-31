using System.Threading;
using System.Threading.Tasks;

namespace SmartEventAI.Aplicacion.Servicios
{
    /// <summary>Puerto hacia com.CorreoEnviado. Implementado en Infraestructura.</summary>
    public interface ICorreoEnviadoRepositorio
    {
        /// <summary>True si ya existe un envío con Estado='ENVIADO' para esta reserva (para reenvío idempotente, CA-07).</summary>
        Task<bool> YaFueEnviadoAsync(int idReserva, CancellationToken cancellationToken);

        Task RegistrarAsync(
            int idReserva, string destinatario, string asunto, bool exitoso, string? error, CancellationToken cancellationToken);
    }
}
