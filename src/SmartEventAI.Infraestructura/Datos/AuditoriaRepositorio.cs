using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SmartEventAI.Aplicacion.Servicios;

namespace SmartEventAI.Infraestructura.Datos
{
    public class AuditoriaRepositorio : IAuditoriaRepositorio
    {
        private readonly ConexionFactory _conexionFactory;

        public AuditoriaRepositorio(ConexionFactory conexionFactory) => _conexionFactory = conexionFactory;

        public async Task<List<CorreoEnviadoResumen>> ListarCorreosRecientesAsync(int cantidad, CancellationToken cancellationToken)
        {
            const string sql = @"SELECT TOP (@Cantidad) IdCorreo, IdReserva, Destinatario, Asunto, FechaIntento, Estado, Error
                                  FROM com.CorreoEnviado ORDER BY FechaIntento DESC;";
            var resultado = new List<CorreoEnviadoResumen>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@Cantidad", cantidad);
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new CorreoEnviadoResumen(
                    lector.GetInt32(0), lector.GetInt32(1), lector.GetString(2), lector.GetString(3),
                    lector.GetDateTime(4), lector.GetString(5), lector.IsDBNull(6) ? null : lector.GetString(6)));
            }
            return resultado;
        }

        public async Task<List<AnalisisIAResumen>> ListarAnalisisRecientesAsync(int cantidad, CancellationToken cancellationToken)
        {
            const string sql = @"SELECT TOP (@Cantidad) IdAnalisis, IdReserva, Modelo, NivelRiesgo, Exitoso, Error, Fecha
                                  FROM evt.AnalisisIA ORDER BY Fecha DESC;";
            var resultado = new List<AnalisisIAResumen>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@Cantidad", cantidad);
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new AnalisisIAResumen(
                    lector.GetInt32(0), lector.GetInt32(1), lector.GetString(2),
                    lector.IsDBNull(3) ? null : lector.GetString(3), lector.GetBoolean(4),
                    lector.IsDBNull(5) ? null : lector.GetString(5), lector.GetDateTime(6)));
            }
            return resultado;
        }
    }
}
