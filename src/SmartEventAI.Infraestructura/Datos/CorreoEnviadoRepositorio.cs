using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SmartEventAI.Aplicacion.Servicios;

namespace SmartEventAI.Infraestructura.Datos
{
    public class CorreoEnviadoRepositorio : ICorreoEnviadoRepositorio
    {
        private readonly ConexionFactory _conexionFactory;

        public CorreoEnviadoRepositorio(ConexionFactory conexionFactory) => _conexionFactory = conexionFactory;

        public async Task<bool> YaFueEnviadoAsync(int idReserva, CancellationToken cancellationToken)
        {
            const string sql = @"SELECT TOP 1 1 FROM com.CorreoEnviado
                                  WHERE IdReserva = @IdReserva AND Estado = 'ENVIADO';";
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@IdReserva", idReserva);
            var resultado = await comando.ExecuteScalarAsync(cancellationToken);
            return resultado is not null;
        }

        public async Task RegistrarAsync(
            int idReserva, string destinatario, string asunto, bool exitoso, string? error, CancellationToken cancellationToken)
        {
            const string sql = @"INSERT INTO com.CorreoEnviado (IdReserva, Destinatario, Asunto, Estado, Error)
                                  VALUES (@IdReserva, @Destinatario, @Asunto, @Estado, @Error);";
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@IdReserva", idReserva);
            comando.Parameters.Add(new SqlParameter("@Destinatario", SqlDbType.NVarChar, 150) { Value = destinatario });
            comando.Parameters.Add(new SqlParameter("@Asunto", SqlDbType.NVarChar, 200) { Value = asunto });
            comando.Parameters.Add(new SqlParameter("@Estado", SqlDbType.NVarChar, 10) { Value = exitoso ? "ENVIADO" : "ERROR" });
            comando.Parameters.Add(new SqlParameter("@Error", SqlDbType.NVarChar, 500) { Value = (object?)error ?? DBNull.Value });
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
