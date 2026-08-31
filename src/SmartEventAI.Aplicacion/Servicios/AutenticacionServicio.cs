using System.Threading;
using System.Threading.Tasks;
using SmartEventAI.Dominio.Modelos;

namespace SmartEventAI.Aplicacion.Servicios
{
    /// <summary>Puerto hacia la persistencia de usuarios. Implementado en Infraestructura.</summary>
    public interface IUsuarioRepositorio
    {
        Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken);
        Task RegistrarIntentoFallidoAsync(int idUsuario, int maxIntentos, int minutosBloqueo, CancellationToken cancellationToken);
        Task ResetearIntentosAsync(int idUsuario, CancellationToken cancellationToken);
    }

    public enum ResultadoAutenticacion { Exitoso, CredencialesInvalidas, UsuarioInactivo, UsuarioBloqueado }

    public record RespuestaAutenticacion(ResultadoAutenticacion Resultado, Usuario? Usuario, string Mensaje);

    public interface IAutenticacionServicio
    {
        Task<RespuestaAutenticacion> AutenticarAsync(string nombreUsuario, string password, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Orquesta la autenticación: consulta el usuario, verifica el hash,
    /// controla intentos fallidos y bloqueo temporal. No conoce SQL Server
    /// (depende de la abstracción IUsuarioRepositorio) ni WinForms.
    /// </summary>
    public class AutenticacionServicio : IAutenticacionServicio
    {
        private const int MaxIntentos = 5;
        private const int MinutosBloqueo = 15;

        private readonly IUsuarioRepositorio _usuarioRepositorio;

        public AutenticacionServicio(IUsuarioRepositorio usuarioRepositorio)
        {
            _usuarioRepositorio = usuarioRepositorio;
        }

        public async Task<RespuestaAutenticacion> AutenticarAsync(
            string nombreUsuario, string password, CancellationToken cancellationToken)
        {
            var usuario = await _usuarioRepositorio.ObtenerPorNombreUsuarioAsync(nombreUsuario, cancellationToken);

            // Mensaje genérico e idéntico si el usuario no existe o la clave es incorrecta:
            // nunca revelar cuál de las dos falló.
            const string mensajeGenerico = "Usuario o contraseña incorrectos.";

            if (usuario is null)
                return new RespuestaAutenticacion(ResultadoAutenticacion.CredencialesInvalidas, null, mensajeGenerico);

            if (!usuario.Estado)
                return new RespuestaAutenticacion(ResultadoAutenticacion.UsuarioInactivo, null, "El usuario está inactivo.");

            if (usuario.EstaBloqueado)
                return new RespuestaAutenticacion(
                    ResultadoAutenticacion.UsuarioBloqueado, null,
                    $"Usuario bloqueado temporalmente. Intente nuevamente después de {usuario.BloqueadoHasta:HH:mm}.");

            if (!PasswordHasher.Verificar(password, usuario.PasswordHash))
            {
                await _usuarioRepositorio.RegistrarIntentoFallidoAsync(
                    usuario.IdUsuario, MaxIntentos, MinutosBloqueo, cancellationToken);
                return new RespuestaAutenticacion(ResultadoAutenticacion.CredencialesInvalidas, null, mensajeGenerico);
            }

            await _usuarioRepositorio.ResetearIntentosAsync(usuario.IdUsuario, cancellationToken);
            return new RespuestaAutenticacion(ResultadoAutenticacion.Exitoso, usuario, "Autenticación exitosa.");
        }
    }
}
