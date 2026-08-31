using System;
using Microsoft.Data.SqlClient;

namespace SmartEventAI.Infraestructura.Datos
{
    /// <summary>
    /// Único punto de creación de SqlConnection. Nunca mantiene una conexión
    /// global abierta: cada método de repositorio abre/cierra la suya con
    /// "await using". La cadena de conexión se lee de la variable de entorno
    /// SQLCONNECTIONSTRING (o de User Secrets en desarrollo) — nunca hardcodeada.
    /// </summary>
    public sealed class ConexionFactory
    {
        private readonly string _cadenaConexion;

        public ConexionFactory(string? cadenaConexion = null)
        {
            _cadenaConexion = cadenaConexion
                ?? Environment.GetEnvironmentVariable("SQLCONNECTIONSTRING")
                ?? throw new InvalidOperationException(
                    "No se encontró la cadena de conexión. Defina la variable de entorno " +
                    "SQLCONNECTIONSTRING o configure User Secrets (ver README, sección 4).");
        }

        public SqlConnection CrearConexion() => new SqlConnection(_cadenaConexion);
    }
}
