using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Dominio.Modelos;

namespace SmartEventAI.Infraestructura.Datos
{
    /// <summary>
    /// Acceso a seg.Usuario. Usa exclusivamente el procedimiento almacenado
    /// para lectura (seg.sp_Usuario_Autenticar) y sentencias parametrizadas
    /// para las actualizaciones de control de acceso — nunca concatena
    /// valores del usuario en SQL. Abre y cierra su propia conexión por
    /// operación con "await using": no mantiene estado de conexión global.
    /// </summary>
    public class UsuarioRepositorio : IUsuarioRepositorio
    {
        private readonly ConexionFactory _conexionFactory;

        public UsuarioRepositorio(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);

            await using var comando = new SqlCommand("seg.sp_Usuario_Autenticar", conexion)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            comando.Parameters.Add(new SqlParameter("@NombreUsuario", System.Data.SqlDbType.NVarChar, 50)
            {
                Value = nombreUsuario
            });

            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            if (!await lector.ReadAsync(cancellationToken))
                return null;

            return new Usuario
            {
                IdUsuario = lector.GetInt32(lector.GetOrdinal("IdUsuario")),
                NombreUsuario = lector.GetString(lector.GetOrdinal("NombreUsuario")),
                PasswordHash = lector.GetString(lector.GetOrdinal("PasswordHash")),
                Rol = Enum.Parse<RolUsuario>(lector.GetString(lector.GetOrdinal("Rol"))),
                Estado = lector.GetBoolean(lector.GetOrdinal("Estado")),
                IntentosFallidos = lector.GetInt32(lector.GetOrdinal("IntentosFallidos")),
                BloqueadoHasta = lector.IsDBNull(lector.GetOrdinal("BloqueadoHasta"))
                    ? null
                    : lector.GetDateTime(lector.GetOrdinal("BloqueadoHasta"))
            };
        }

        public async Task RegistrarIntentoFallidoAsync(
            int idUsuario, int maxIntentos, int minutosBloqueo, CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE seg.Usuario
                SET IntentosFallidos = IntentosFallidos + 1,
                    BloqueadoHasta = CASE
                        WHEN IntentosFallidos + 1 >= @MaxIntentos
                        THEN DATEADD(MINUTE, @MinutosBloqueo, SYSUTCDATETIME())
                        ELSE BloqueadoHasta
                    END,
                    FechaModificacion = SYSUTCDATETIME()
                WHERE IdUsuario = @IdUsuario;";

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@IdUsuario", idUsuario);
            comando.Parameters.AddWithValue("@MaxIntentos", maxIntentos);
            comando.Parameters.AddWithValue("@MinutosBloqueo", minutosBloqueo);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task ResetearIntentosAsync(int idUsuario, CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE seg.Usuario
                SET IntentosFallidos = 0, BloqueadoHasta = NULL, FechaModificacion = SYSUTCDATETIME()
                WHERE IdUsuario = @IdUsuario;";

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@IdUsuario", idUsuario);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
