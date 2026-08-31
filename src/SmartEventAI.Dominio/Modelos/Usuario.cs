namespace SmartEventAI.Dominio.Modelos
{
    public enum RolUsuario { ADMINISTRADOR, COORDINADOR }

    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public RolUsuario Rol { get; set; }
        public bool Estado { get; set; }
        public int IntentosFallidos { get; set; }
        public System.DateTime? BloqueadoHasta { get; set; }

        public bool EstaBloqueado => BloqueadoHasta.HasValue && BloqueadoHasta.Value > System.DateTime.UtcNow;
    }
}
