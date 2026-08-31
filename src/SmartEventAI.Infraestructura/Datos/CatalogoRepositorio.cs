using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SmartEventAI.Aplicacion.Servicios;

namespace SmartEventAI.Infraestructura.Datos
{
    /// <summary>
    /// Lecturas y escrituras simples de catálogos (clientes, salones,
    /// recursos): SELECT/INSERT/UPDATE parametrizados y baja lógica
    /// (Estado = 0). No usa procedimientos almacenados porque el
    /// mantenimiento de catálogo es CRUD directo sin reglas de negocio
    /// complejas — los 6 SP obligatorios del examen cubren autenticación y
    /// reservas.
    /// </summary>
    public class CatalogoRepositorio : ICatalogoRepositorio
    {
        private readonly ConexionFactory _conexionFactory;

        public CatalogoRepositorio(ConexionFactory conexionFactory) => _conexionFactory = conexionFactory;

        public async Task<List<ClienteResumen>> ListarClientesActivosAsync(CancellationToken cancellationToken)
        {
            const string sql = @"SELECT IdCliente, Identificacion, Nombres, Email
                                  FROM evt.Cliente WHERE Estado = 1 ORDER BY Nombres;";
            var resultado = new List<ClienteResumen>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new ClienteResumen(
                    lector.GetInt32(0), lector.GetString(1), lector.GetString(2), lector.GetString(3)));
            }
            return resultado;
        }

        public async Task<List<SalonResumen>> ListarSalonesActivosAsync(CancellationToken cancellationToken)
        {
            const string sql = @"SELECT IdSalon, Nombre, Capacidad, TarifaBase
                                  FROM evt.Salon WHERE Estado = 1 ORDER BY Nombre;";
            var resultado = new List<SalonResumen>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new SalonResumen(
                    lector.GetInt32(0), lector.GetString(1), lector.GetInt32(2), lector.GetDecimal(3)));
            }
            return resultado;
        }

        public async Task<List<RecursoResumen>> ListarRecursosActivosAsync(CancellationToken cancellationToken)
        {
            const string sql = @"SELECT IdRecurso, Nombre, Tipo, StockTotal, PrecioUnitario
                                  FROM evt.Recurso WHERE Estado = 1 ORDER BY Nombre;";
            var resultado = new List<RecursoResumen>();

            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(new RecursoResumen(
                    lector.GetInt32(0), lector.GetString(1), lector.GetString(2),
                    lector.GetInt32(3), lector.GetDecimal(4)));
            }
            return resultado;
        }

        public async Task<(bool Exitoso, string Mensaje)> GuardarClienteAsync(
            int? idCliente, string identificacion, string nombres, string email, string? telefono, string usuario,
            CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);

            try
            {
                if (idCliente is null or 0)
                {
                    const string sql = @"INSERT INTO evt.Cliente (Identificacion, Nombres, Email, Telefono, UsuarioCreacion)
                                          VALUES (@Identificacion, @Nombres, @Email, @Telefono, @Usuario);";
                    await using var comando = new SqlCommand(sql, conexion);
                    AgregarParametrosCliente(comando, identificacion, nombres, email, telefono, usuario);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                else
                {
                    const string sql = @"UPDATE evt.Cliente
                                          SET Identificacion = @Identificacion, Nombres = @Nombres, Email = @Email,
                                              Telefono = @Telefono, FechaModificacion = SYSUTCDATETIME()
                                          WHERE IdCliente = @IdCliente;";
                    await using var comando = new SqlCommand(sql, conexion);
                    AgregarParametrosCliente(comando, identificacion, nombres, email, telefono, usuario);
                    comando.Parameters.AddWithValue("@IdCliente", idCliente.Value);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                return (true, "Cliente guardado correctamente.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) // violación de índice único (Identificacion duplicada)
            {
                return (false, "Ya existe un cliente con esa identificación.");
            }
        }

        private static void AgregarParametrosCliente(
            SqlCommand comando, string identificacion, string nombres, string email, string? telefono, string usuario)
        {
            comando.Parameters.Add(new SqlParameter("@Identificacion", SqlDbType.NVarChar, 20) { Value = identificacion });
            comando.Parameters.Add(new SqlParameter("@Nombres", SqlDbType.NVarChar, 150) { Value = nombres });
            comando.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 150) { Value = email });
            comando.Parameters.Add(new SqlParameter("@Telefono", SqlDbType.NVarChar, 20) { Value = (object?)telefono ?? DBNull.Value });
            comando.Parameters.Add(new SqlParameter("@Usuario", SqlDbType.NVarChar, 50) { Value = usuario });
        }

        public async Task InactivarClienteAsync(int idCliente, CancellationToken cancellationToken)
        {
            const string sql = "UPDATE evt.Cliente SET Estado = 0, FechaModificacion = SYSUTCDATETIME() WHERE IdCliente = @Id;";
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@Id", idCliente);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<(bool Exitoso, string Mensaje)> GuardarSalonAsync(
            int? idSalon, string nombre, int capacidad, decimal tarifaBase, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            try
            {
                if (idSalon is null or 0)
                {
                    const string sql = "INSERT INTO evt.Salon (Nombre, Capacidad, TarifaBase) VALUES (@Nombre, @Capacidad, @Tarifa);";
                    await using var comando = new SqlCommand(sql, conexion);
                    comando.Parameters.AddWithValue("@Nombre", nombre);
                    comando.Parameters.AddWithValue("@Capacidad", capacidad);
                    comando.Parameters.AddWithValue("@Tarifa", tarifaBase);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                else
                {
                    const string sql = @"UPDATE evt.Salon SET Nombre = @Nombre, Capacidad = @Capacidad, TarifaBase = @Tarifa,
                                          FechaModificacion = SYSUTCDATETIME() WHERE IdSalon = @Id;";
                    await using var comando = new SqlCommand(sql, conexion);
                    comando.Parameters.AddWithValue("@Nombre", nombre);
                    comando.Parameters.AddWithValue("@Capacidad", capacidad);
                    comando.Parameters.AddWithValue("@Tarifa", tarifaBase);
                    comando.Parameters.AddWithValue("@Id", idSalon.Value);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                return (true, "Salón guardado correctamente.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return (false, "Ya existe un salón con ese nombre.");
            }
        }

        public async Task InactivarSalonAsync(int idSalon, CancellationToken cancellationToken)
        {
            const string sql = "UPDATE evt.Salon SET Estado = 0, FechaModificacion = SYSUTCDATETIME() WHERE IdSalon = @Id;";
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@Id", idSalon);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<(bool Exitoso, string Mensaje)> GuardarRecursoAsync(
            int? idRecurso, string nombre, string tipo, int stockTotal, decimal precioUnitario, CancellationToken cancellationToken)
        {
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            try
            {
                if (idRecurso is null or 0)
                {
                    const string sql = @"INSERT INTO evt.Recurso (Nombre, Tipo, StockTotal, PrecioUnitario)
                                          VALUES (@Nombre, @Tipo, @Stock, @Precio);";
                    await using var comando = new SqlCommand(sql, conexion);
                    comando.Parameters.AddWithValue("@Nombre", nombre);
                    comando.Parameters.AddWithValue("@Tipo", tipo);
                    comando.Parameters.AddWithValue("@Stock", stockTotal);
                    comando.Parameters.AddWithValue("@Precio", precioUnitario);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                else
                {
                    const string sql = @"UPDATE evt.Recurso SET Nombre = @Nombre, Tipo = @Tipo, StockTotal = @Stock,
                                          PrecioUnitario = @Precio, FechaModificacion = SYSUTCDATETIME() WHERE IdRecurso = @Id;";
                    await using var comando = new SqlCommand(sql, conexion);
                    comando.Parameters.AddWithValue("@Nombre", nombre);
                    comando.Parameters.AddWithValue("@Tipo", tipo);
                    comando.Parameters.AddWithValue("@Stock", stockTotal);
                    comando.Parameters.AddWithValue("@Precio", precioUnitario);
                    comando.Parameters.AddWithValue("@Id", idRecurso.Value);
                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                return (true, "Recurso guardado correctamente.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return (false, "Ya existe un recurso con ese nombre.");
            }
        }

        public async Task InactivarRecursoAsync(int idRecurso, CancellationToken cancellationToken)
        {
            const string sql = "UPDATE evt.Recurso SET Estado = 0, FechaModificacion = SYSUTCDATETIME() WHERE IdRecurso = @Id;";
            await using var conexion = _conexionFactory.CrearConexion();
            await conexion.OpenAsync(cancellationToken);
            await using var comando = new SqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@Id", idRecurso);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
