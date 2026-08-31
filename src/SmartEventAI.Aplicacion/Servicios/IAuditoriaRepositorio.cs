using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SmartEventAI.Aplicacion.Servicios
{
    public record CorreoEnviadoResumen(
        int IdCorreo, int IdReserva, string Destinatario, string Asunto,
        System.DateTime FechaIntento, string Estado, string? Error);

    public record AnalisisIAResumen(
        int IdAnalisis, int IdReserva, string Modelo, string? NivelRiesgo,
        bool Exitoso, string? Error, System.DateTime Fecha);

    /// <summary>Puerto de solo lectura hacia las tablas de auditoría (com.CorreoEnviado, evt.AnalisisIA).</summary>
    public interface IAuditoriaRepositorio
    {
        Task<List<CorreoEnviadoResumen>> ListarCorreosRecientesAsync(int cantidad, CancellationToken cancellationToken);
        Task<List<AnalisisIAResumen>> ListarAnalisisRecientesAsync(int cantidad, CancellationToken cancellationToken);
    }
}
