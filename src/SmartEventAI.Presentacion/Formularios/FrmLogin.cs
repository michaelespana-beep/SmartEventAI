using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Dominio.Modelos;
using SmartEventAI.Presentacion.Tema;

namespace SmartEventAI.Presentacion.Formularios
{
    /// <summary>
    /// FrmLogin — autenticación, bloqueo temporal tras intentos fallidos,
    /// mensajes seguros. La capa de presentación NO contiene SQL: delega
    /// en IAutenticacionServicio (Aplicacion/Servicios).
    /// </summary>
    public partial class FrmLogin : Form
    {
        private Panel pnlTelarana = null!;
        private Panel pnlTarjeta = null!;
        private Label lblTitulo = null!;
        private Label lblSubtitulo = null!;
        private Label lblUsuario = null!;
        private Label lblPassword = null!;
        private TextBox txtUsuario = null!;
        private TextBox txtPassword = null!;
        private Button btnIngresar = null!;
        private Label lblMensaje = null!;

        private readonly IAutenticacionServicio _autenticacionServicio;

        /// <summary>Usuario autenticado, disponible después de un DialogResult.OK.</summary>
        public Usuario? UsuarioAutenticado { get; private set; }

        public FrmLogin(IAutenticacionServicio autenticacionServicio)
        {
            _autenticacionServicio = autenticacionServicio;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            SuspendLayout();

            Text = "SmartEvent AI — Acceso";
            ClientSize = new Size(920, 560);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TemaAracnido.AplicarFormularioBase(this);

            // ---- Panel decorativo de fondo con telaraña ----
            pnlTelarana = new Panel { Dock = DockStyle.Fill, BackColor = TemaAracnido.FondoObsidiana };
            pnlTelarana.Paint += PnlTelarana_Paint;
            Controls.Add(pnlTelarana);

            // ---- Barra superior mínima (mover/cerrar, sin marco nativo) ----
            var pnlBarra = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.Transparent };
            var btnCerrar = new Label
            {
                Text = "✕", ForeColor = TemaAracnido.TextoSecundario, Font = new Font("Segoe UI", 11f),
                Cursor = Cursors.Hand, AutoSize = false, Size = new Size(32, 32),
                TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Right
            };
            btnCerrar.Click += (s, e) => Application.Exit();
            btnCerrar.MouseEnter += (s, e) => btnCerrar.ForeColor = TemaAracnido.RojoViudaNegra;
            btnCerrar.MouseLeave += (s, e) => btnCerrar.ForeColor = TemaAracnido.TextoSecundario;
            pnlBarra.Controls.Add(btnCerrar);
            pnlBarra.MouseDown += (s, e) => ArrastrarVentana();
            pnlTelarana.Controls.Add(pnlBarra);

            // ---- Tarjeta central de acceso ----
            pnlTarjeta = new Panel
            {
                Size = new Size(360, 420),
                BackColor = TemaAracnido.FondoPanel,
                Anchor = AnchorStyles.None
            };
            pnlTarjeta.Paint += (s, e) =>
            {
                // Borde sutil para que la tarjeta blanca resalte sobre el fondo claro.
                using var plumaBorde = new Pen(TemaAracnido.HiloTelaranaSuave, 1.5f);
                e.Graphics.DrawRectangle(plumaBorde, 0, 0, pnlTarjeta.Width - 1, pnlTarjeta.Height - 1);
                TemaAracnido.DibujarArana(e.Graphics, new PointF(pnlTarjeta.Width - 26, 10), 1.1f, TemaAracnido.RojoViudaNegra);
            };
            pnlTelarana.Controls.Add(pnlTarjeta);
            pnlTelarana.Resize += (s, e) => CentrarTarjeta();
            CentrarTarjeta();

            lblTitulo = new Label
            {
                Text = "SmartEvent AI",
                Font = TemaAracnido.FuenteTitulo,
                ForeColor = TemaAracnido.TextoPrincipal,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(28, 36),
                Size = new Size(300, 36)
            };
            pnlTarjeta.Controls.Add(lblTitulo);

            lblSubtitulo = new Label
            {
                Text = "Reservas, recursos y comunicación para eventos",
                Font = TemaAracnido.FuenteSubtitulo,
                ForeColor = TemaAracnido.TextoSecundario,
                AutoSize = false,
                Location = new Point(28, 74),
                Size = new Size(304, 36)
            };
            pnlTarjeta.Controls.Add(lblSubtitulo);

            lblUsuario = CrearEtiquetaCampo("Usuario", 28, 140);
            pnlTarjeta.Controls.Add(lblUsuario);
            txtUsuario = new TextBox { Location = new Point(28, 162), Size = new Size(304, 28) };
            TemaAracnido.EstilizarCampoTexto(txtUsuario);
            pnlTarjeta.Controls.Add(txtUsuario);

            lblPassword = CrearEtiquetaCampo("Contraseña", 28, 210);
            pnlTarjeta.Controls.Add(lblPassword);
            txtPassword = new TextBox { Location = new Point(28, 232), Size = new Size(304, 28), UseSystemPasswordChar = true };
            TemaAracnido.EstilizarCampoTexto(txtPassword);
            pnlTarjeta.Controls.Add(txtPassword);

            btnIngresar = new Button
            {
                Text = "INGRESAR",
                Location = new Point(28, 288),
                Size = new Size(304, 40)
            };
            TemaAracnido.EstilizarBotonPrimario(btnIngresar);
            btnIngresar.Click += BtnIngresar_Click;
            pnlTarjeta.Controls.Add(btnIngresar);

            lblMensaje = new Label
            {
                Text = string.Empty,
                ForeColor = TemaAracnido.RojoViudaNegraHover,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                Location = new Point(28, 338),
                Size = new Size(304, 40)
            };
            pnlTarjeta.Controls.Add(lblMensaje);

            AcceptButton = btnIngresar;
            ResumeLayout(false);
        }

        private Label CrearEtiquetaCampo(string texto, int x, int y) => new Label
        {
            Text = texto,
            ForeColor = TemaAracnido.TextoSecundario,
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = false,
            Location = new Point(x, y),
            Size = new Size(200, 16)
        };

        private void CentrarTarjeta()
        {
            pnlTarjeta.Location = new Point(
                (pnlTelarana.Width - pnlTarjeta.Width) / 2,
                (pnlTelarana.Height - pnlTarjeta.Height) / 2);
        }

        private void PnlTelarana_Paint(object? sender, PaintEventArgs e)
        {
            var area = pnlTelarana.ClientRectangle;
            TemaAracnido.DibujarTelarana(e.Graphics, area, new Point(area.Left, area.Top), radios: 8, aros: 6);
            TemaAracnido.DibujarTelarana(e.Graphics, area, new Point(area.Right, area.Bottom), radios: 8, aros: 6);
        }

        private bool _arrastrando;
        private Point _puntoInicial;

        private void ArrastrarVentana()
        {
            _arrastrando = true;
            _puntoInicial = Cursor.Position;
            MouseMove += (s, e) =>
            {
                if (!_arrastrando) return;
                var actual = Cursor.Position;
                Location = new Point(Location.X + (actual.X - _puntoInicial.X), Location.Y + (actual.Y - _puntoInicial.Y));
                _puntoInicial = actual;
            };
            MouseUp += (s, e) => _arrastrando = false;
        }

        private async void BtnIngresar_Click(object? sender, EventArgs e)
        {
            lblMensaje.ForeColor = TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(txtUsuario.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblMensaje.Text = "Ingrese usuario y contraseña.";
                return;
            }

            btnIngresar.Enabled = false;
            try
            {
                // El formulario nunca calcula ni compara el hash: delega todo en el servicio.
                var respuesta = await _autenticacionServicio.AutenticarAsync(
                    txtUsuario.Text.Trim(), txtPassword.Text, CancellationToken.None);

                if (respuesta.Resultado != ResultadoAutenticacion.Exitoso)
                {
                    lblMensaje.Text = respuesta.Mensaje; // Mensaje ya sanitizado por el servicio.
                    return;
                }

                UsuarioAutenticado = respuesta.Usuario;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception)
            {
                // Nunca mostrar el stack trace ni el mensaje técnico real al usuario.
                lblMensaje.Text = "No se pudo conectar con el servidor. Intente nuevamente.";
            }
            finally
            {
                btnIngresar.Enabled = true;
            }
        }
    }
}
