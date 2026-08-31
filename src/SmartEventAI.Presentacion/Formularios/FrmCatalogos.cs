using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Presentacion.Tema;

namespace SmartEventAI.Presentacion.Formularios
{
    /// <summary>
    /// FrmCatalogos — alta/edición/inactivación de clientes, salones y
    /// recursos en tres pestañas. Toda la persistencia pasa por
    /// ICatalogoRepositorio (SQL vive solo en Infraestructura).
    /// </summary>
    public partial class FrmCatalogos : Form
    {
        private readonly ICatalogoRepositorio _catalogoRepositorio;
        private readonly string _usuarioActual;

        private TabControl tabs = null!;

        // --- Clientes ---
        private DataGridView grillaClientes = null!;
        private TextBox txtClienteId = null!, txtClienteNombres = null!, txtClienteEmail = null!, txtClienteTelefono = null!;
        private int? _idClienteSeleccionado;

        // --- Salones ---
        private DataGridView grillaSalones = null!;
        private TextBox txtSalonNombre = null!;
        private NumericUpDown numSalonCapacidad = null!, numSalonTarifa = null!;
        private int? _idSalonSeleccionado;

        // --- Recursos ---
        private DataGridView grillaRecursos = null!;
        private TextBox txtRecursoNombre = null!, txtRecursoTipo = null!;
        private NumericUpDown numRecursoStock = null!, numRecursoPrecio = null!;
        private int? _idRecursoSeleccionado;

        private Label lblMensaje = null!;

        public FrmCatalogos(ICatalogoRepositorio catalogoRepositorio, string usuarioActual)
        {
            _catalogoRepositorio = catalogoRepositorio;
            _usuarioActual = usuarioActual;
            InitializeComponent();
            Load += async (s, e) => await RecargarTodo();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Catálogos — SmartEvent AI";
            Size = new Size(820, 560);
            TemaAracnido.AplicarFormularioBase(this);

            tabs = new TabControl { Location = new Point(12, 12), Size = new Size(780, 460) };
            tabs.TabPages.Add(ConstruirPestanaClientes());
            tabs.TabPages.Add(ConstruirPestanaSalones());
            tabs.TabPages.Add(ConstruirPestanaRecursos());
            Controls.Add(tabs);

            lblMensaje = new Label { Location = new Point(12, 480), Size = new Size(780, 24), ForeColor = TemaAracnido.RojoViudaNegraHover };
            Controls.Add(lblMensaje);

            ResumeLayout(false);
        }

        // ================= CLIENTES =================
        private TabPage ConstruirPestanaClientes()
        {
            var pagina = new TabPage("Clientes") { BackColor = TemaAracnido.FondoObsidiana };

            grillaClientes = CrearGrillaSoloLectura();
            grillaClientes.Columns.Add("IdCliente", "ID");
            grillaClientes.Columns.Add("Identificacion", "Identificación");
            grillaClientes.Columns.Add("Nombres", "Nombres");
            grillaClientes.Columns.Add("Email", "Email");
            grillaClientes.Location = new Point(10, 10);
            grillaClientes.Size = new Size(740, 200);
            grillaClientes.CellClick += (s, e) => SeleccionarFilaCliente(e.RowIndex);
            pagina.Controls.Add(grillaClientes);

            txtClienteId = new TextBox { Location = new Point(10, 220), Size = new Size(140, 26) };
            TemaAracnido.EstilizarCampoTexto(txtClienteId);
            pagina.Controls.Add(CrearEtiqueta("Identificación", 10, 202));
            pagina.Controls.Add(txtClienteId);

            txtClienteNombres = new TextBox { Location = new Point(160, 220), Size = new Size(260, 26) };
            TemaAracnido.EstilizarCampoTexto(txtClienteNombres);
            pagina.Controls.Add(CrearEtiqueta("Nombres / Razón social", 160, 202));
            pagina.Controls.Add(txtClienteNombres);

            txtClienteEmail = new TextBox { Location = new Point(430, 220), Size = new Size(200, 26) };
            TemaAracnido.EstilizarCampoTexto(txtClienteEmail);
            pagina.Controls.Add(CrearEtiqueta("Email", 430, 202));
            pagina.Controls.Add(txtClienteEmail);

            txtClienteTelefono = new TextBox { Location = new Point(640, 220), Size = new Size(110, 26) };
            TemaAracnido.EstilizarCampoTexto(txtClienteTelefono);
            pagina.Controls.Add(CrearEtiqueta("Teléfono", 640, 202));
            pagina.Controls.Add(txtClienteTelefono);

            var btnNuevo = CrearBoton("Nuevo", 10, 264);
            btnNuevo.Click += (s, e) => LimpiarFormularioCliente();
            var btnGuardar = CrearBoton("Guardar", 140, 264);
            btnGuardar.Click += async (s, e) => await GuardarCliente();
            var btnInactivar = CrearBoton("Inactivar", 270, 264);
            btnInactivar.Click += async (s, e) => await InactivarCliente();
            pagina.Controls.Add(btnNuevo);
            pagina.Controls.Add(btnGuardar);
            pagina.Controls.Add(btnInactivar);

            return pagina;
        }

        private void SeleccionarFilaCliente(int rowIndex)
        {
            if (rowIndex < 0) return;
            var fila = grillaClientes.Rows[rowIndex];
            _idClienteSeleccionado = Convert.ToInt32(fila.Cells["IdCliente"].Value);
            txtClienteId.Text = fila.Cells["Identificacion"].Value?.ToString();
            txtClienteNombres.Text = fila.Cells["Nombres"].Value?.ToString();
            txtClienteEmail.Text = fila.Cells["Email"].Value?.ToString();
        }

        private void LimpiarFormularioCliente()
        {
            _idClienteSeleccionado = null;
            txtClienteId.Text = txtClienteNombres.Text = txtClienteEmail.Text = txtClienteTelefono.Text = string.Empty;
        }

        private async System.Threading.Tasks.Task GuardarCliente()
        {
            lblMensaje.Text = string.Empty;
            if (string.IsNullOrWhiteSpace(txtClienteId.Text) || string.IsNullOrWhiteSpace(txtClienteNombres.Text)
                || string.IsNullOrWhiteSpace(txtClienteEmail.Text))
            {
                lblMensaje.Text = "Identificación, nombres y email son obligatorios.";
                return;
            }
            var (exitoso, mensaje) = await _catalogoRepositorio.GuardarClienteAsync(
                _idClienteSeleccionado, txtClienteId.Text.Trim(), txtClienteNombres.Text.Trim(),
                txtClienteEmail.Text.Trim(), string.IsNullOrWhiteSpace(txtClienteTelefono.Text) ? null : txtClienteTelefono.Text.Trim(),
                _usuarioActual, CancellationToken.None);
            lblMensaje.ForeColor = exitoso ? TemaAracnido.TextoSecundario : TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = mensaje;
            if (exitoso) { LimpiarFormularioCliente(); await CargarClientes(); }
        }

        private async System.Threading.Tasks.Task InactivarCliente()
        {
            if (_idClienteSeleccionado is null) { lblMensaje.Text = "Seleccione un cliente en la grilla."; return; }
            await _catalogoRepositorio.InactivarClienteAsync(_idClienteSeleccionado.Value, CancellationToken.None);
            LimpiarFormularioCliente();
            await CargarClientes();
        }

        private async System.Threading.Tasks.Task CargarClientes()
        {
            grillaClientes.Rows.Clear();
            foreach (var c in await _catalogoRepositorio.ListarClientesActivosAsync(CancellationToken.None))
                grillaClientes.Rows.Add(c.IdCliente, c.Identificacion, c.Nombres, c.Email);
        }

        // ================= SALONES =================
        private TabPage ConstruirPestanaSalones()
        {
            var pagina = new TabPage("Salones") { BackColor = TemaAracnido.FondoObsidiana };

            grillaSalones = CrearGrillaSoloLectura();
            grillaSalones.Columns.Add("IdSalon", "ID");
            grillaSalones.Columns.Add("Nombre", "Nombre");
            grillaSalones.Columns.Add("Capacidad", "Capacidad");
            grillaSalones.Columns.Add("TarifaBase", "Tarifa base");
            grillaSalones.Location = new Point(10, 10);
            grillaSalones.Size = new Size(740, 200);
            grillaSalones.CellClick += (s, e) => SeleccionarFilaSalon(e.RowIndex);
            pagina.Controls.Add(grillaSalones);

            txtSalonNombre = new TextBox { Location = new Point(10, 220), Size = new Size(260, 26) };
            TemaAracnido.EstilizarCampoTexto(txtSalonNombre);
            pagina.Controls.Add(CrearEtiqueta("Nombre", 10, 202));
            pagina.Controls.Add(txtSalonNombre);

            numSalonCapacidad = new NumericUpDown { Location = new Point(280, 220), Size = new Size(120, 26), Minimum = 1, Maximum = 10000, Value = 50 };
            pagina.Controls.Add(CrearEtiqueta("Capacidad", 280, 202));
            pagina.Controls.Add(numSalonCapacidad);

            numSalonTarifa = new NumericUpDown { Location = new Point(410, 220), Size = new Size(120, 26), Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Value = 100 };
            pagina.Controls.Add(CrearEtiqueta("Tarifa base $", 410, 202));
            pagina.Controls.Add(numSalonTarifa);

            var btnNuevo = CrearBoton("Nuevo", 10, 264);
            btnNuevo.Click += (s, e) => LimpiarFormularioSalon();
            var btnGuardar = CrearBoton("Guardar", 140, 264);
            btnGuardar.Click += async (s, e) => await GuardarSalon();
            var btnInactivar = CrearBoton("Inactivar", 270, 264);
            btnInactivar.Click += async (s, e) => await InactivarSalon();
            pagina.Controls.Add(btnNuevo);
            pagina.Controls.Add(btnGuardar);
            pagina.Controls.Add(btnInactivar);

            return pagina;
        }

        private void SeleccionarFilaSalon(int rowIndex)
        {
            if (rowIndex < 0) return;
            var fila = grillaSalones.Rows[rowIndex];
            _idSalonSeleccionado = Convert.ToInt32(fila.Cells["IdSalon"].Value);
            txtSalonNombre.Text = fila.Cells["Nombre"].Value?.ToString();
            numSalonCapacidad.Value = Convert.ToInt32(fila.Cells["Capacidad"].Value);
            numSalonTarifa.Value = Convert.ToDecimal(fila.Cells["TarifaBase"].Value);
        }

        private void LimpiarFormularioSalon()
        {
            _idSalonSeleccionado = null;
            txtSalonNombre.Text = string.Empty;
            numSalonCapacidad.Value = 50;
            numSalonTarifa.Value = 100;
        }

        private async System.Threading.Tasks.Task GuardarSalon()
        {
            lblMensaje.Text = string.Empty;
            if (string.IsNullOrWhiteSpace(txtSalonNombre.Text)) { lblMensaje.Text = "El nombre es obligatorio."; return; }
            var (exitoso, mensaje) = await _catalogoRepositorio.GuardarSalonAsync(
                _idSalonSeleccionado, txtSalonNombre.Text.Trim(), (int)numSalonCapacidad.Value, numSalonTarifa.Value, CancellationToken.None);
            lblMensaje.ForeColor = exitoso ? TemaAracnido.TextoSecundario : TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = mensaje;
            if (exitoso) { LimpiarFormularioSalon(); await CargarSalones(); }
        }

        private async System.Threading.Tasks.Task InactivarSalon()
        {
            if (_idSalonSeleccionado is null) { lblMensaje.Text = "Seleccione un salón en la grilla."; return; }
            await _catalogoRepositorio.InactivarSalonAsync(_idSalonSeleccionado.Value, CancellationToken.None);
            LimpiarFormularioSalon();
            await CargarSalones();
        }

        private async System.Threading.Tasks.Task CargarSalones()
        {
            grillaSalones.Rows.Clear();
            foreach (var s in await _catalogoRepositorio.ListarSalonesActivosAsync(CancellationToken.None))
                grillaSalones.Rows.Add(s.IdSalon, s.Nombre, s.Capacidad, s.TarifaBase);
        }

        // ================= RECURSOS =================
        private TabPage ConstruirPestanaRecursos()
        {
            var pagina = new TabPage("Recursos") { BackColor = TemaAracnido.FondoObsidiana };

            grillaRecursos = CrearGrillaSoloLectura();
            grillaRecursos.Columns.Add("IdRecurso", "ID");
            grillaRecursos.Columns.Add("Nombre", "Nombre");
            grillaRecursos.Columns.Add("Tipo", "Tipo");
            grillaRecursos.Columns.Add("StockTotal", "Stock");
            grillaRecursos.Columns.Add("PrecioUnitario", "Precio");
            grillaRecursos.Location = new Point(10, 10);
            grillaRecursos.Size = new Size(740, 200);
            grillaRecursos.CellClick += (s, e) => SeleccionarFilaRecurso(e.RowIndex);
            pagina.Controls.Add(grillaRecursos);

            txtRecursoNombre = new TextBox { Location = new Point(10, 220), Size = new Size(220, 26) };
            TemaAracnido.EstilizarCampoTexto(txtRecursoNombre);
            pagina.Controls.Add(CrearEtiqueta("Nombre", 10, 202));
            pagina.Controls.Add(txtRecursoNombre);

            txtRecursoTipo = new TextBox { Location = new Point(240, 220), Size = new Size(150, 26) };
            TemaAracnido.EstilizarCampoTexto(txtRecursoTipo);
            pagina.Controls.Add(CrearEtiqueta("Tipo", 240, 202));
            pagina.Controls.Add(txtRecursoTipo);

            numRecursoStock = new NumericUpDown { Location = new Point(400, 220), Size = new Size(100, 26), Minimum = 0, Maximum = 100000, Value = 10 };
            pagina.Controls.Add(CrearEtiqueta("Stock", 400, 202));
            pagina.Controls.Add(numRecursoStock);

            numRecursoPrecio = new NumericUpDown { Location = new Point(510, 220), Size = new Size(100, 26), Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Value = 10 };
            pagina.Controls.Add(CrearEtiqueta("Precio unit. $", 510, 202));
            pagina.Controls.Add(numRecursoPrecio);

            var btnNuevo = CrearBoton("Nuevo", 10, 264);
            btnNuevo.Click += (s, e) => LimpiarFormularioRecurso();
            var btnGuardar = CrearBoton("Guardar", 140, 264);
            btnGuardar.Click += async (s, e) => await GuardarRecurso();
            var btnInactivar = CrearBoton("Inactivar", 270, 264);
            btnInactivar.Click += async (s, e) => await InactivarRecurso();
            pagina.Controls.Add(btnNuevo);
            pagina.Controls.Add(btnGuardar);
            pagina.Controls.Add(btnInactivar);

            return pagina;
        }

        private void SeleccionarFilaRecurso(int rowIndex)
        {
            if (rowIndex < 0) return;
            var fila = grillaRecursos.Rows[rowIndex];
            _idRecursoSeleccionado = Convert.ToInt32(fila.Cells["IdRecurso"].Value);
            txtRecursoNombre.Text = fila.Cells["Nombre"].Value?.ToString();
            txtRecursoTipo.Text = fila.Cells["Tipo"].Value?.ToString();
            numRecursoStock.Value = Convert.ToInt32(fila.Cells["StockTotal"].Value);
            numRecursoPrecio.Value = Convert.ToDecimal(fila.Cells["PrecioUnitario"].Value);
        }

        private void LimpiarFormularioRecurso()
        {
            _idRecursoSeleccionado = null;
            txtRecursoNombre.Text = txtRecursoTipo.Text = string.Empty;
            numRecursoStock.Value = 10;
            numRecursoPrecio.Value = 10;
        }

        private async System.Threading.Tasks.Task GuardarRecurso()
        {
            lblMensaje.Text = string.Empty;
            if (string.IsNullOrWhiteSpace(txtRecursoNombre.Text) || string.IsNullOrWhiteSpace(txtRecursoTipo.Text))
            {
                lblMensaje.Text = "Nombre y tipo son obligatorios.";
                return;
            }
            var (exitoso, mensaje) = await _catalogoRepositorio.GuardarRecursoAsync(
                _idRecursoSeleccionado, txtRecursoNombre.Text.Trim(), txtRecursoTipo.Text.Trim(),
                (int)numRecursoStock.Value, numRecursoPrecio.Value, CancellationToken.None);
            lblMensaje.ForeColor = exitoso ? TemaAracnido.TextoSecundario : TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = mensaje;
            if (exitoso) { LimpiarFormularioRecurso(); await CargarRecursos(); }
        }

        private async System.Threading.Tasks.Task InactivarRecurso()
        {
            if (_idRecursoSeleccionado is null) { lblMensaje.Text = "Seleccione un recurso en la grilla."; return; }
            await _catalogoRepositorio.InactivarRecursoAsync(_idRecursoSeleccionado.Value, CancellationToken.None);
            LimpiarFormularioRecurso();
            await CargarRecursos();
        }

        private async System.Threading.Tasks.Task CargarRecursos()
        {
            grillaRecursos.Rows.Clear();
            foreach (var r in await _catalogoRepositorio.ListarRecursosActivosAsync(CancellationToken.None))
                grillaRecursos.Rows.Add(r.IdRecurso, r.Nombre, r.Tipo, r.StockTotal, r.PrecioUnitario);
        }

        // ================= COMUNES =================
        private async System.Threading.Tasks.Task RecargarTodo()
        {
            try
            {
                await CargarClientes();
                await CargarSalones();
                await CargarRecursos();
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudieron cargar los catálogos. Verifique la conexión.";
            }
        }

        private static Label CrearEtiqueta(string texto, int x, int y) => new Label
        {
            Text = texto, ForeColor = TemaAracnido.TextoSecundario, Font = new Font("Segoe UI", 8f),
            Location = new Point(x, y), AutoSize = true
        };

        private static Button CrearBoton(string texto, int x, int y)
        {
            var boton = new Button { Text = texto, Location = new Point(x, y), Size = new Size(120, 32) };
            TemaAracnido.EstilizarBotonPrimario(boton);
            return boton;
        }

        private static DataGridView CrearGrillaSoloLectura()
        {
            var grilla = new DataGridView
            {
                ReadOnly = true, AllowUserToAddRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EnableHeadersVisualStyles = false
            };
            grilla.DefaultCellStyle.BackColor = TemaAracnido.FondoPanel;
            grilla.DefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            grilla.DefaultCellStyle.SelectionBackColor = TemaAracnido.RojoViudaNegra;
            grilla.DefaultCellStyle.SelectionForeColor = Color.White;
            grilla.ColumnHeadersDefaultCellStyle.BackColor = TemaAracnido.FondoObsidiana;
            grilla.ColumnHeadersDefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            return grilla;
        }
    }
}
