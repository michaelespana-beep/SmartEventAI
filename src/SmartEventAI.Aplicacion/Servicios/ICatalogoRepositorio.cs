using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SmartEventAI.Aplicacion.Servicios
{
    public record ClienteResumen(int IdCliente, string Identificacion, string Nombres, string Email);
    public record SalonResumen(int IdSalon, string Nombre, int Capacidad, decimal TarifaBase);
    public record RecursoResumen(int IdRecurso, string Nombre, string Tipo, int StockTotal, decimal PrecioUnitario);

    /// <summary>Puerto de lectura/escritura hacia los catálogos. Implementado en Infraestructura.</summary>
    public interface ICatalogoRepositorio
    {
        Task<List<ClienteResumen>> ListarClientesActivosAsync(CancellationToken cancellationToken);
        Task<List<SalonResumen>> ListarSalonesActivosAsync(CancellationToken cancellationToken);
        Task<List<RecursoResumen>> ListarRecursosActivosAsync(CancellationToken cancellationToken);

        Task<(bool Exitoso, string Mensaje)> GuardarClienteAsync(
            int? idCliente, string identificacion, string nombres, string email, string? telefono, string usuario, CancellationToken cancellationToken);
        Task InactivarClienteAsync(int idCliente, CancellationToken cancellationToken);

        Task<(bool Exitoso, string Mensaje)> GuardarSalonAsync(
            int? idSalon, string nombre, int capacidad, decimal tarifaBase, CancellationToken cancellationToken);
        Task InactivarSalonAsync(int idSalon, CancellationToken cancellationToken);

        Task<(bool Exitoso, string Mensaje)> GuardarRecursoAsync(
            int? idRecurso, string nombre, string tipo, int stockTotal, decimal precioUnitario, CancellationToken cancellationToken);
        Task InactivarRecursoAsync(int idRecurso, CancellationToken cancellationToken);
    }
}
