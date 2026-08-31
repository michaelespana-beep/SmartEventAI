using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SmartEventAI.Dominio.Modelos;

namespace SmartEventAI.Aplicacion.Servicios
{
    public record DetalleGuardar(int IdRecurso, int Cantidad, decimal PrecioUnitario, decimal PorcentajeDescuento);

    public record ReservaGuardarSolicitud(
        int? IdReserva,
        int IdCliente,
        int IdSalon,
        DateOnly FechaEvento,
        TimeOnly HoraInicio,
        TimeOnly HoraFin,
        int NumeroInvitados,
        decimal DescuentoGlobal,
        string? Observacion,
        string Usuario,
        IReadOnlyList<DetalleGuardar> Detalle);

    public record ReservaGuardarResultado(bool Exitoso, int IdReserva, string Codigo, string Mensaje);
    public record CambiarEstadoResultado(bool Exitoso, string Mensaje);
    public record ReservaResumenLista(
        int IdReserva, string Codigo, string Cliente, string Salon,
        DateOnly FechaEvento, TimeOnly HoraInicio, TimeOnly HoraFin, string Estado, decimal Total);

    /// <summary>Puerto hacia la persistencia de reservas. Implementado en Infraestructura con SqlClient + TVP.</summary>
    public interface IReservaRepositorio
    {
        Task<ReservaGuardarResultado> GuardarAsync(ReservaGuardarSolicitud solicitud, CancellationToken cancellationToken);

        Task<CambiarEstadoResultado> CambiarEstadoAsync(
            int idReserva, EstadoReserva nuevoEstado, string usuario, string? motivo, CancellationToken cancellationToken);

        Task<IReadOnlyList<ReservaResumenLista>> ConsultarAsync(
            string? codigo, int? idCliente, int? idSalon, EstadoReserva? estado,
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken);

        Task<Reserva?> ObtenerPorIdAsync(int idReserva, CancellationToken cancellationToken);
    }
}
