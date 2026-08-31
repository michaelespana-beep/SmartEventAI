using System;
using System.Drawing;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Dominio.Modelos;
using SmartEventAI.Presentacion.Tema;

namespace SmartEventAI.Presentacion.Formularios
{
    /// <summary>
    /// FrmPrincipal — contenedor MDI, menú por permisos, usuario autenticado,
    /// cierre de sesión y estado de conectividad. No contiene SQL ni lógica
    /// de negocio: solo aloja los formularios hijos y decide qué mostrar
    /// según el rol.
    /// </summary>
    public partial class FrmPrincipal : Form
    {
        private readonly Usuario _usuarioActual;
        private readonly IReservaRepositorio _reservaRepositorio;
        private readonly ICatalogoRepositorio _catalogoRepositorio;
        private readonly ICorreoServicio _correoServicio;
        private readonly IAuditoriaRepositorio _auditoriaRepositorio;

        private MenuStrip menu = null!;
        private StatusStrip barraEstado = null!;
        private ToolStripStatusLabel lblUsuarioActual = null!;
        private ToolStripStatusLabel lblConectividad = null!;

        public FrmPrincipal(
            Usuario usuarioActual,
            IReservaRepositorio reservaRepositorio,
            ICatalogoRepositorio catalogoRepositorio,
            ICorreoServicio correoServicio,
            IAuditoriaRepositorio auditoriaRepositorio)
        {
            _usuarioActual = usuarioActual;
            _reservaRepositorio = reservaRepositorio;
            _catalogoRepositorio = catalogoRepositorio;
            _correoServicio = correoServicio;
            _auditoriaRepositorio = auditoriaRepositorio;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            Text = "SmartEvent AI";
            IsMdiContainer = true;
            WindowState = FormWindowState.Maximized;
            TemaAracnido.AplicarFormularioBase(this);

            // IMPORTANTE: no se agrega un Panel decorativo con Dock=Fill aquí.
            // En un formulario MDI (IsMdiContainer=true), .NET envía el control
            // interno MdiClient (donde viven las ventanas hijas) al fondo del
            // z-order; cualquier Panel propio con Dock=Fill que agreguemos
            // queda POR ENCIMA y tapa por completo a los formularios hijos,
            // aunque estos sí se hayan abierto correctamente. Por eso la
            // telaraña se dibuja directamente sobre el Form (este.Paint),
            // que sí queda detrás de MdiClient sin taparlo.
            Paint += (s, e) =>
            {
                var area = ClientRectangle;
                TemaAracnido.DibujarTelarana(e.Graphics, area, new Point(area.Left, area.Top), radios: 6, aros: 5);
                TemaAracnido.DibujarArana(e.Graphics, new PointF(60, 60), 1.6f, TemaAracnido.RojoViudaNegra);
            };

            ConstruirMenu();
            ConstruirBarraEstado();

            ResumeLayout(false);
        }

        private void ConstruirMenu()
        {
            menu = new MenuStrip
            {
                BackColor = TemaAracnido.FondoPanel,
                ForeColor = TemaAracnido.TextoPrincipal,
                Renderer = new ToolStripProfessionalRenderer(new TemaAracnidoColorTable())
            };

            var miReservas = new ToolStripMenuItem("Reservas");
            miReservas.DropDownItems.Add("Nueva reserva", null, (s, e) => AbrirReserva(null));
            miReservas.DropDownItems.Add("Consultar reservas", null, (s, e) => AbrirConsultaReservas());
            menu.Items.Add(miReservas);

            var miCatalogos = new ToolStripMenuItem("Catálogos");
            miCatalogos.DropDownItems.Add("Clientes, salones y recursos", null, (s, e) => AbrirCatalogos());
            menu.Items.Add(miCatalogos);

            // Solo ADMINISTRADOR ve auditoría e integraciones.
            if (_usuarioActual.Rol == RolUsuario.ADMINISTRADOR)
            {
                var miAuditoria = new ToolStripMenuItem("Auditoría");
                miAuditoria.DropDownItems.Add("Correos y análisis IA", null, (s, e) => AbrirAuditoria());
                menu.Items.Add(miAuditoria);
            }

            var miSesion = new ToolStripMenuItem("Sesión");
            miSesion.DropDownItems.Add("Cerrar sesión", null, CerrarSesion_Click);
            miSesion.DropDownItems.Add("Salir", null, (s, e) => Application.Exit());
            menu.Items.Add(miSesion);

            MainMenuStrip = menu;
            Controls.Add(menu);
        }

        private void ConstruirBarraEstado()
        {
            barraEstado = new StatusStrip { BackColor = TemaAracnido.FondoPanel };

            lblUsuarioActual = new ToolStripStatusLabel
            {
                Text = $"{_usuarioActual.NombreUsuario}  ·  {_usuarioActual.Rol}",
                ForeColor = TemaAracnido.TextoPrincipal
            };
            lblConectividad = new ToolStripStatusLabel
            {
                Text = "● Conectado",
                ForeColor = Color.FromArgb(90, 200, 120),
                Spring = false,
                Alignment = ToolStripItemAlignment.Right
            };

            barraEstado.Items.Add(lblUsuarioActual);
            barraEstado.Items.Add(new ToolStripStatusLabel { Spring = true }); // separador flexible
            barraEstado.Items.Add(lblConectividad);
            Controls.Add(barraEstado);
        }

        /// <summary>Abre FrmReservaEdicion como hijo MDI (nueva reserva o edición si se pasa idReserva).</summary>
        private void AbrirReserva(int? idReserva)
        {
            var frm = new FrmReservaEdicion(_reservaRepositorio, _catalogoRepositorio, _correoServicio, _usuarioActual, idReserva)
            {
                MdiParent = this
            };
            frm.Show();
        }

        private void AbrirConsultaReservas()
        {
            var frm = new FrmReservasConsulta(_reservaRepositorio, _catalogoRepositorio, idReserva => AbrirReserva(idReserva))
            {
                MdiParent = this
            };
            frm.Show();
        }

        private void AbrirCatalogos()
        {
            var frm = new FrmCatalogos(_catalogoRepositorio, _usuarioActual.NombreUsuario)
            {
                MdiParent = this
            };
            frm.Show();
        }

        private void AbrirAuditoria()
        {
            var frm = new FrmAuditoriaIntegraciones(_auditoriaRepositorio)
            {
                MdiParent = this
            };
            frm.Show();
        }

        private void CerrarSesion_Click(object? sender, EventArgs e)
        {
            var confirmar = MessageBox.Show(
                "¿Cerrar la sesión actual?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmar != DialogResult.Yes) return;

            CerrarSesionSolicitado = true;
            Close();
        }

        /// <summary>
        /// True si el usuario pidió "Cerrar sesión" (Program.cs debe volver
        /// a mostrar FrmLogin). False si cerró la ventana normalmente
        /// (Program.cs debe terminar la aplicación).
        /// </summary>
        public bool CerrarSesionSolicitado { get; private set; }
    }
}
