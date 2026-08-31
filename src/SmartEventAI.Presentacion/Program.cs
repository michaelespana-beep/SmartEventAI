using System;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Infraestructura.Datos;
using SmartEventAI.Integraciones.Correo;
using SmartEventAI.Presentacion.Formularios;

namespace SmartEventAI.Presentacion
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Composición manual de dependencias (raíz de composición).
            // Todo depende de abstracciones (I...Repositorio, I...Servicio);
            // solo aquí se conocen las implementaciones concretas.
            ConexionFactory conexionFactory;
            try
            {
                conexionFactory = new ConexionFactory();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Configuración incompleta",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            IUsuarioRepositorio usuarioRepositorio = new UsuarioRepositorio(conexionFactory);
            IAutenticacionServicio autenticacionServicio = new AutenticacionServicio(usuarioRepositorio);
            IReservaRepositorio reservaRepositorio = new ReservaRepositorio(conexionFactory);
            ICatalogoRepositorio catalogoRepositorio = new CatalogoRepositorio(conexionFactory);
            ICorreoEnviadoRepositorio correoEnviadoRepositorio = new CorreoEnviadoRepositorio(conexionFactory);
            ICorreoServicio correoServicio = new CorreoServicio(correoEnviadoRepositorio);
            IAuditoriaRepositorio auditoriaRepositorio = new AuditoriaRepositorio(conexionFactory);

            // Bucle login <-> principal: "Cerrar sesión" en FrmPrincipal vuelve
            // aquí y reabre FrmLogin sin reiniciar el proceso completo.
            while (true)
            {
                using var frmLogin = new FrmLogin(autenticacionServicio);
                if (frmLogin.ShowDialog() != DialogResult.OK || frmLogin.UsuarioAutenticado is null)
                    return; // Cerró el login sin autenticarse: termina la app.

                using var frmPrincipal = new FrmPrincipal(
                    frmLogin.UsuarioAutenticado, reservaRepositorio, catalogoRepositorio, correoServicio, auditoriaRepositorio);
                Application.Run(frmPrincipal);

                if (!frmPrincipal.CerrarSesionSolicitado)
                    return; // Cerró la ventana principal normalmente: termina la app.
                // Si pidió cerrar sesión, el bucle vuelve a mostrar FrmLogin.
            }
        }
    }
}
