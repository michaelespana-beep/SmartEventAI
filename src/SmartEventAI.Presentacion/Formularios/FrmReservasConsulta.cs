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
    /// FrmReservasConsulta — filtros combinados (código, salón, estado,
    /// rango de fechas) contra evt.sp_Reserva_Consultar, con cancelación de
    /// la búsqueda en curso si el usuario dispara una nueva antes de que
    /// termine la anterior (CancellationToken).
    /// </summary>
    public partial class FrmReservasConsulta : Form
    {
        private readonly IReservaRepositorio _reservaRepositorio;
        private readonly ICatalogoRepositorio _catalogoRepositorio;
        private readonly Action<int> _abrirReserva;

        private CancellationTokenSource? _ctsBusquedaActual;

        private TextBox txtCodigo = null!;
        private ComboBox cboSalon = null!;
        private ComboBox cboEstado = null!;
        private DateTimePicker dtpDesde = null!;
        private DateTimePicker dtpHasta = null!;
        private CheckBox chkUsarFechas = null!;
        private Button btnBuscar = null!;
        private DataGridView grilla = null!;
        private Label lblEstadoBusqueda = null!;

        public FrmReservasConsulta(
            IReservaRepositorio reservaRepositorio,
            ICatalogoRepositorio catalogoRepositorio,
            Action<int> abrirReserva)
        {
            _reservaRepositorio = reservaRepositorio;
            _catalogoRepositorio = catalogoRepositorio;
            _abrirReserva = abrirReserva;
            InitializeComponent();
            Load += async (s, e) => await CargarCombosYBuscar();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Consultar reservas — SmartEvent AI";
            Size = new Size(920, 560);
            TemaAracnido.AplicarFormularioBase(this);

            var pnlFiltros = new GroupBox
            {
                Text = "Filtros", ForeColor = TemaAracnido.TextoSecundario,
                Location = new Point(12, 12), Size = new Size(880, 100)
            };

            txtCodigo = new TextBox { Location = new Point(16, 30), Size = new Size(160, 26) };
            TemaAracnido.EstilizarCampoTexto(txtCodigo);
            pnlFiltros.Controls.Add(CrearEtiqueta("Código (parcial)", 16, 12));
            pnlFiltros.Controls.Add(txtCodigo);

            cboSalon = new ComboBox { Location = new Point(190, 30), Size = new Size(200, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            pnlFiltros.Controls.Add(CrearEtiqueta("Salón", 190, 12));
            pnlFiltros.Controls.Add(cboSalon);

            cboEstado = new ComboBox { Location = new Point(404, 30), Size = new Size(150, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            cboEstado.Items.Add("(todos)");
            foreach (var estado in Enum.GetValues<EstadoReserva>()) cboEstado.Items.Add(estado.ToString());
            cboEstado.SelectedIndex = 0;
            pnlFiltros.Controls.Add(CrearEtiqueta("Estado", 404, 12));
            pnlFiltros.Controls.Add(cboEstado);

            chkUsarFechas = new CheckBox { Text = "Filtrar por fecha", Location = new Point(570, 32), AutoSize = true, ForeColor = TemaAracnido.TextoPrincipal };
            pnlFiltros.Controls.Add(chkUsarFechas);

            dtpDesde = new DateTimePicker { Location = new Point(570, 58), Size = new Size(120, 26), Format = DateTimePickerFormat.Short, Enabled = false };
            dtpHasta = new DateTimePicker { Location = new Point(700, 58), Size = new Size(120, 26), Format = DateTimePickerFormat.Short, Enabled = false };
            chkUsarFechas.CheckedChanged += (s, e) => dtpDesde.Enabled = dtpHasta.Enabled = chkUsarFechas.Checked;
            pnlFiltros.Controls.Add(dtpDesde);
            pnlFiltros.Controls.Add(dtpHasta);

            btnBuscar = new Button { Text = "Buscar", Location = new Point(16, 62), Size = new Size(130, 30) };
            TemaAracnido.EstilizarBotonPrimario(btnBuscar);
            btnBuscar.Click += async (s, e) => await EjecutarBusqueda();
            pnlFiltros.Controls.Add(btnBuscar);

            Controls.Add(pnlFiltros);

            grilla = new DataGridView
            {
                Location = new Point(12, 122), Size = new Size(880, 360),
                ReadOnly = true, AllowUserToAddRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EnableHeadersVisualStyles = false
            };
            grilla.DefaultCellStyle.BackColor = TemaAracnido.FondoPanel;
            grilla.DefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            grilla.DefaultCellStyle.SelectionBackColor = TemaAracnido.RojoViudaNegra;
            grilla.DefaultCellStyle.SelectionForeColor = Color.White;
            grilla.ColumnHeadersDefaultCellStyle.BackColor = TemaAracnido.FondoObsidiana;
            grilla.ColumnHeadersDefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            grilla.Columns.Add("Codigo", "Código");
            grilla.Columns.Add("Cliente", "Cliente");
            grilla.Columns.Add("Salon", "Salón");
            grilla.Columns.Add("FechaEvento", "Fecha");
            grilla.Columns.Add("Horario", "Horario");
            grilla.Columns.Add("Estado", "Estado");
            grilla.Columns.Add("Total", "Total");
            grilla.CellDoubleClick += Grilla_CellDoubleClick;
            Controls.Add(grilla);

            lblEstadoBusqueda = new Label
            {
                Location = new Point(12, 492), Size = new Size(880, 24), ForeColor = TemaAracnido.TextoSecundario
            };
            Controls.Add(lblEstadoBusqueda);

            var lblAyuda = new Label
            {
                Text = "Doble clic en una fila para abrir la reserva.",
                Location = new Point(12, 514), Size = new Size(880, 20), ForeColor = TemaAracnido.TextoSecundario,
                Font = new Font("Segoe UI", 8f, FontStyle.Italic)
            };
            Controls.Add(lblAyuda);

            ResumeLayout(false);
        }

        private static Label CrearEtiqueta(string texto, int x, int y) => new Label
        {
            Text = texto, ForeColor = TemaAracnido.TextoSecundario, Font = new Font("Segoe UI", 8f),
            Location = new Point(x, y), AutoSize = true
        };

        private async System.Threading.Tasks.Task CargarCombosYBuscar()
        {
            try
            {
                var salones = await _catalogoRepositorio.ListarSalonesActivosAsync(CancellationToken.None);
                cboSalon.Items.Add("(todos)");
                foreach (var salon in salones) cboSalon.Items.Add(salon);
                cboSalon.DisplayMember = nameof(SalonResumen.Nombre);
                cboSalon.SelectedIndex = 0;
            }
            catch (Exception)
            {
                lblEstadoBusqueda.Text = "No se pudieron cargar los salones.";
            }
            await EjecutarBusqueda();
        }

        /// <summary>
        /// Cancela cualquier búsqueda anterior todavía en curso antes de
        /// lanzar una nueva: evita que una respuesta lenta y vieja
        /// sobrescriba los resultados de una búsqueda más reciente.
        /// </summary>
        private async System.Threading.Tasks.Task EjecutarBusqueda()
        {
            _ctsBusquedaActual?.Cancel();
            var cts = new CancellationTokenSource();
            _ctsBusquedaActual = cts;

            btnBuscar.Enabled = false;
            lblEstadoBusqueda.Text = "Buscando...";
            try
            {
                string? codigo = string.IsNullOrWhiteSpace(txtCodigo.Text) ? null : txtCodigo.Text.Trim();
                int? idSalon = cboSalon.SelectedItem is SalonResumen s ? s.IdSalon : null;
                EstadoReserva? estado = cboEstado.SelectedIndex > 0
                    ? Enum.Parse<EstadoReserva>((string)cboEstado.SelectedItem!) : null;
                DateOnly? desde = chkUsarFechas.Checked ? DateOnly.FromDateTime(dtpDesde.Value) : null;
                DateOnly? hasta = chkUsarFechas.Checked ? DateOnly.FromDateTime(dtpHasta.Value) : null;

                var resultados = await _reservaRepositorio.ConsultarAsync(
                    codigo, null, idSalon, estado, desde, hasta, cts.Token);

                if (cts.Token.IsCancellationRequested) return; // una búsqueda más nueva ya está en curso

                grilla.Rows.Clear();
                foreach (var r in resultados)
                {
                    grilla.Rows.Add(r.Codigo, r.Cliente, r.Salon, r.FechaEvento.ToString("dd/MM/yyyy"),
                        $"{r.HoraInicio:HH:mm}-{r.HoraFin:HH:mm}", r.Estado, r.Total.ToString("C2"));
                    grilla.Rows[^1].Tag = r.IdReserva;
                }
                lblEstadoBusqueda.Text = $"{resultados.Count} reserva(s) encontrada(s).";
            }
            catch (OperationCanceledException)
            {
                // Búsqueda reemplazada por una más nueva: no es un error, se ignora.
            }
            catch (Exception)
            {
                lblEstadoBusqueda.Text = "No se pudo consultar. Verifique la conexión.";
            }
            finally
            {
                if (_ctsBusquedaActual == cts) btnBuscar.Enabled = true;
            }
        }

        private void Grilla_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (grilla.Rows[e.RowIndex].Tag is int idReserva)
                _abrirReserva(idReserva);
        }
    }
}
