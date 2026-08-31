using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Dominio.Modelos;

namespace SmartEventAI.Infraestructura.Datos
{
    /// <summary>
    /// Acceso a evt.Reserva / evt.ReservaDetalle. La transacción cabecera-detalle
    /// vive en SQL (evt.sp_Reserva_Guardar): aquí solo se arma el TVP y se
    /// invoca el procedimiento, nunca se hace INSERT fila por fila desde .NET.
    /// </summary>
    public class ReservaRepositorio : IReservaRepositorio
    {
        private readonly ConexionFactory _conexionFactory;

        public ReservaRepositorio(ConexionFactory conexionFactory) => _conexionFactory = conexionFactory;

        private static SqlParameter CrearParametroDetalle(IReadOnlyList<DetalleGuardar> detalle)
        {
            var tabla = new DataTable();
            tabla.Columns.Add("IdRecurso", typeof(int));
            tabla.Columns.Add("Cantidad", typeof(int));
            tabla.Columns.Add("PrecioUnitario", typeof(decimal));
            tabla.Columns.Add("PorcentajeDescuento", typeof(decimal));

            foreach (var d in detalle)
                tabla.Rows.Add(d.IdRecurso, d.Cantidad, d.PrecioUnitario, d.PorcentajeDescuento);

            return new SqlParameter("@Detalle", SqlDbType.Structured)
            {
                TypeName = "evt.ReservaDetalleTVP",
                Value = tabla
            };
        }

        public async Task<ReservaGuardarResultado> GuardarAsync(
            ReservaGuardarSolicitud s, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand("evt.sp_Reserva_Guardar", conexion)
            {
                CommandType = CommandType.StoredProcedure
            };

            var pIdReserva = new SqlParameter("@IdReserva", SqlDbType.Int)
            {
                Direction = ParameterDirection.InputOutput,
                Value = (object?)s.IdReserva ?? DBNull.Value
            };
            var pCodigo = new SqlParameter("@Codigo", SqlDbType.NVarChar, 20)
            {
                Direction = ParameterDirection.InputOutput,
                Value = DBNull.Value
            };
            var pMensaje = new SqlParameter("@Mensaje", SqlDbType.NVarChar, 300)
            {
                Direction = ParameterDirection.Output
            };

            comando.Parameters.Add(pIdReserva);
            comando.Parameters.Add(pCodigo);
            comando.Parameters.AddWithValue("@IdCliente", s.IdCliente);
            comando.Parameters.AddWithValue("@IdSalon", s.IdSalon);
            comando.Parameters.AddWithValue("@FechaEvento", s.FechaEvento.ToDateTime(TimeOnly.MinValue));
            comando.Parameters.AddWithValue("@HoraInicio", s.HoraInicio.ToTimeSpan());
            comando.Parameters.AddWithValue("@HoraFin", s.HoraFin.ToTimeSpan());
            comando.Parameters.AddWithValue("@NumeroInvitados", s.NumeroInvitados);
            comando.Parameters.AddWithValue("@DescuentoGlobal", s.DescuentoGlobal);
            comando.Parameters.AddWithValue("@Observacion", (object?)s.Observacion ?? DBNull.Value);
            comando.Parameters.AddWithValue("@Usuario", s.Usuario);
            comando.Parameters.Add(CrearParametroDetalle(s.Detalle));
            comando.Parameters.Add(pMensaje);

            await comando.ExecuteNonQueryAsync(cancellationToken);

            string mensaje = pMensaje.Value as string ?? "Sin respuesta del servidor.";
            bool exitoso = pIdReserva.Value != DBNull.Value && mensaje.StartsWith("Reserva guardada", StringComparison.OrdinalIgnoreCase);

            return new ReservaGuardarResultado(
                exitoso,
                exitoso ? Convert.ToInt32(pIdReserva.Value) : 0,
                exitoso ? (pCodigo.Value as string ?? string.Empty) : string.Empty,
                mensaje);
        }

        public async Task<CambiarEstadoResultado> CambiarEstadoAsync(
            int idReserva, EstadoReserva nuevoEstado, string usuario, string? motivo, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand("evt.sp_Reserva_CambiarEstado", conexion)
            {
                CommandType = CommandType.StoredProcedure
            };

            comando.Parameters.AddWithValue("@IdReserva", idReserva);
            comando.Parameters.AddWithValue("@NuevoEstado", nuevoEstado.ToString());
            comando.Parameters.AddWithValue("@Usuario", usuario);
            comando.Parameters.AddWithValue("@Motivo", (object?)motivo ?? DBNull.Value);
            var pMensaje = new SqlParameter("@Mensaje", SqlDbType.NVarChar, 300)
            {
                Direction = ParameterDirection.Output
            };
            comando.Parameters.Add(pMensaje);

            await comando.ExecuteNonQueryAsync(cancellationToken);

            string mensaje = pMensaje.Value as string ?? "Sin respuesta del servidor.";
            bool exitoso = mensaje.Contains("correctamente", StringComparison.OrdinalIgnoreCase);
            return new CambiarEstadoResultado(exitoso, mensaje);
        }

        public async Task<IReadOnlyList<ReservaResumenLista>> ConsultarAsync(
            string? codigo, int? idCliente, int? idSalon, EstadoReserva? estado,
            DateOnly? fechaDesde, DateOnly? fechaHasta, CancellationToken cancellationToken)
        {
            var resultado = new List<ReservaResumenLista>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand("evt.sp_Reserva_Consultar", conexion)
            {
                CommandType = CommandType.StoredProcedure
            };
            comando.Parameters.AddWithValue("@Codigo", (object?)codigo ?? DBNull.Value);
            comando.Parameters.AddWithValue("@IdCliente", (object?)idCliente ?? DBNull.Value);
            comando.Parameters.AddWithValue("@IdSalon", (object?)idSalon ?? DBNull.Value);
            comando.Parameters.AddWithValue("@Estado", (object?)estado?.ToString() ?? DBNull.Value);
            comando.Parameters.AddWithValue("@FechaDesde", (object?)fechaDesde?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
            comando.Parameters.AddWithValue("@FechaHasta", (object?)fechaHasta?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);

            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new ReservaResumenLista(
                    lector.GetInt32(lector.GetOrdinal("IdReserva")),
                    lector.GetString(lector.GetOrdinal("Codigo")),
                    lector.GetString(lector.GetOrdinal("Cliente")),
                    lector.GetString(lector.GetOrdinal("Salon")),
                    DateOnly.FromDateTime(lector.GetDateTime(lector.GetOrdinal("FechaEvento"))),
                    TimeOnly.FromTimeSpan(lector.GetTimeSpan(lector.GetOrdinal("HoraInicio"))),
                    TimeOnly.FromTimeSpan(lector.GetTimeSpan(lector.GetOrdinal("HoraFin"))),
                    lector.GetString(lector.GetOrdinal("Estado")),
                    lector.GetDecimal(lector.GetOrdinal("Total"))));
            }
            return resultado;
        }

        public async Task<Reserva?> ObtenerPorIdAsync(int idReserva, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand("evt.sp_Reserva_ObtenerPorId", conexion)
            {
                CommandType = CommandType.StoredProcedure
            };
            comando.Parameters.AddWithValue("@IdReserva", idReserva);

            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            if (!await lector.ReadAsync(cancellationToken))
                return null;

            var reserva = new Reserva
            {
                IdReserva = lector.GetInt32(lector.GetOrdinal("IdReserva")),
                Codigo = lector.GetString(lector.GetOrdinal("Codigo")),
                IdCliente = lector.GetInt32(lector.GetOrdinal("IdCliente")),
                IdSalon = lector.GetInt32(lector.GetOrdinal("IdSalon")),
                FechaEvento = DateOnly.FromDateTime(lector.GetDateTime(lector.GetOrdinal("FechaEvento"))),
                HoraInicio = TimeOnly.FromTimeSpan(lector.GetTimeSpan(lector.GetOrdinal("HoraInicio"))),
                HoraFin = TimeOnly.FromTimeSpan(lector.GetTimeSpan(lector.GetOrdinal("HoraFin"))),
                NumeroInvitados = lector.GetInt32(lector.GetOrdinal("NumeroInvitados")),
                Estado = Enum.Parse<EstadoReserva>(lector.GetString(lector.GetOrdinal("Estado"))),
                Subtotal = lector.GetDecimal(lector.GetOrdinal("Subtotal")),
                DescuentoGlobal = lector.GetDecimal(lector.GetOrdinal("DescuentoGlobal")),
                Impuesto = lector.GetDecimal(lector.GetOrdinal("Impuesto")),
                Total = lector.GetDecimal(lector.GetOrdinal("Total")),
                Observacion = lector.IsDBNull(lector.GetOrdinal("Observacion")) ? null : lector.GetString(lector.GetOrdinal("Observacion"))
            };

            if (!await lector.NextResultAsync(cancellationToken)) return reserva;

            while (await lector.ReadAsync(cancellationToken))
            {
                reserva.Detalles.Add(new ReservaDetalle
                {
                    IdDetalle = lector.GetInt32(lector.GetOrdinal("IdDetalle")),
                    IdReserva = lector.GetInt32(lector.GetOrdinal("IdReserva")),
                    IdRecurso = lector.GetInt32(lector.GetOrdinal("IdRecurso")),
                    NombreRecurso = lector.GetString(lector.GetOrdinal("NombreRecurso")),
                    Cantidad = lector.GetInt32(lector.GetOrdinal("Cantidad")),
                    PrecioUnitario = lector.GetDecimal(lector.GetOrdinal("PrecioUnitario")),
                    PorcentajeDescuento = lector.GetDecimal(lector.GetOrdinal("PorcentajeDescuento"))
                });
            }
            return reserva;
        }
    }
}
