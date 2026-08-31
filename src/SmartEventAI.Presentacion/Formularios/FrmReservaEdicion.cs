using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Dominio.Modelos;
using SmartEventAI.Presentacion.Tema;

namespace SmartEventAI.Presentacion.Formularios
{
    /// <summary>
    /// FrmReservaEdicion — cabecera, búsqueda de cliente/salón, selector de
    /// fecha/hora, grilla editable de detalles, cálculo en tiempo real,
    /// guardar, confirmar y cancelar. Toda la persistencia pasa por
    /// IReservaRepositorio (SQL vive solo en Infraestructura).
    /// </summary>
    public partial class FrmReservaEdicion : Form
    {
        private readonly IReservaRepositorio _reservaRepositorio;
        private readonly ICatalogoRepositorio _catalogoRepositorio;
        private readonly ICorreoServicio _correoServicio;
        private readonly Usuario _usuarioActual;
        private int? _idReservaActual;
        private EstadoReserva _estadoActual = EstadoReserva.BORRADOR;

        private List<SalonResumen> _salones = new();
        private List<RecursoResumen> _recursos = new();

        private ComboBox cboCliente = null!;
        private ComboBox cboSalon = null!;
        private DateTimePicker dtpFecha = null!;
        private NumericUpDown numHoraInicio = null!;
        private NumericUpDown numHoraFin = null!;
        private NumericUpDown numInvitados = null!;
        private NumericUpDown numDescuentoGlobal = null!;
        private TextBox txtObservacion = null!;
        private DataGridView grillaDetalle = null!;
        private Label lblSubtotal = null!;
        private Label lblImpuesto = null!;
        private Label lblTotal = null!;
        private Label lblEstado = null!;
        private Button btnAgregarLinea = null!;
        private Button btnGuardar = null!;
        private Button btnConfirmar = null!;
        private Button btnCancelarReserva = null!;
        private Button btnAnalizarIA = null!;
        private Label lblMensaje = null!;

        public FrmReservaEdicion(
            IReservaRepositorio reservaRepositorio,
            ICatalogoRepositorio catalogoRepositorio,
            ICorreoServicio correoServicio,
            Usuario usuarioActual,
            int? idReservaExistente = null)
        {
            _reservaRepositorio = reservaRepositorio;
            _catalogoRepositorio = catalogoRepositorio;
            _correoServicio = correoServicio;
            _usuarioActual = usuarioActual;
            _idReservaActual = idReservaExistente;
            InitializeComponent();
            Load += async (s, e) => await CargarDatosIniciales();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Reserva — SmartEvent AI";
            Size = new Size(980, 640);
            TemaAracnido.AplicarFormularioBase(this);

            var pnlCabecera = new GroupBox
            {
                Text = "Cabecera",
                ForeColor = TemaAracnido.TextoSecundario,
                Location = new Point(12, 12),
                Size = new Size(940, 150)
            };

            cboCliente = CrearCombo(16, 30, 280);
            pnlCabecera.Controls.Add(CrearEtiqueta("Cliente", 16, 12));
            pnlCabecera.Controls.Add(cboCliente);

            cboSalon = CrearCombo(310, 30, 220);
            cboSalon.SelectedIndexChanged += (s, e) => RecalcularTotales();
            pnlCabecera.Controls.Add(CrearEtiqueta("Salón", 310, 12));
            pnlCabecera.Controls.Add(cboSalon);

            dtpFecha = new DateTimePicker { Location = new Point(544, 30), Size = new Size(140, 26), Format = DateTimePickerFormat.Short };
            pnlCabecera.Controls.Add(CrearEtiqueta("Fecha", 544, 12));
            pnlCabecera.Controls.Add(dtpFecha);

            numHoraInicio = CrearNumeric(698, 30, 60, 0, 23, 9);
            pnlCabecera.Controls.Add(CrearEtiqueta("Hora inicio (0-23)", 698, 12));
            pnlCabecera.Controls.Add(numHoraInicio);

            numHoraFin = CrearNumeric(772, 30, 60, 0, 23, 17);
            pnlCabecera.Controls.Add(CrearEtiqueta("Hora fin (0-23)", 772, 12));
            pnlCabecera.Controls.Add(numHoraFin);

            numInvitados = CrearNumeric(16, 82, 90, 1, 5000, 50);
            pnlCabecera.Controls.Add(CrearEtiqueta("N.º invitados", 16, 64));
            pnlCabecera.Controls.Add(numInvitados);

            numDescuentoGlobal = CrearNumeric(120, 82, 90, 0, 100, 0);
            numDescuentoGlobal.DecimalPlaces = 2;
            numDescuentoGlobal.ValueChanged += (s, e) => RecalcularTotales();
            pnlCabecera.Controls.Add(CrearEtiqueta("Desc. global %", 120, 64));
            pnlCabecera.Controls.Add(numDescuentoGlobal);

            txtObservacion = new TextBox { Location = new Point(230, 82), Size = new Size(430, 26) };
            TemaAracnido.EstilizarCampoTexto(txtObservacion);
            pnlCabecera.Controls.Add(CrearEtiqueta("Observación", 230, 64));
            pnlCabecera.Controls.Add(txtObservacion);

            lblEstado = new Label
            {
                Text = "BORRADOR", ForeColor = TemaAracnido.RojoViudaNegraHover,
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                Location = new Point(700, 82), Size = new Size(200, 26)
            };
            pnlCabecera.Controls.Add(lblEstado);

            Controls.Add(pnlCabecera);

            // ---- Grilla de detalle ----
            var lblDetalle = new Label { Text = "Detalle de recursos/servicios", ForeColor = TemaAracnido.TextoSecundario, Location = new Point(12, 172), AutoSize = true };
            Controls.Add(lblDetalle);

            grillaDetalle = new DataGridView
            {
                Location = new Point(12, 196), Size = new Size(940, 260),
                BackgroundColor = TemaAracnido.FondoPanel,
                GridColor = TemaAracnido.HiloTelarana,
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false
            };
            grillaDetalle.DefaultCellStyle.BackColor = TemaAracnido.FondoPanel;
            grillaDetalle.DefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            grillaDetalle.DefaultCellStyle.SelectionBackColor = TemaAracnido.RojoViudaNegra;
            grillaDetalle.DefaultCellStyle.SelectionForeColor = Color.White;
            grillaDetalle.ColumnHeadersDefaultCellStyle.BackColor = TemaAracnido.FondoObsidiana;
            grillaDetalle.ColumnHeadersDefaultCellStyle.ForeColor = TemaAracnido.TextoPrincipal;
            grillaDetalle.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            grillaDetalle.RowHeadersDefaultCellStyle.BackColor = TemaAracnido.FondoObsidiana;
            grillaDetalle.BackgroundColor = TemaAracnido.FondoPanel;
            ConfigurarColumnasGrilla();
            grillaDetalle.CellValueChanged += (s, e) => RecalcularTotales();
            grillaDetalle.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grillaDetalle.IsCurrentCellDirty) grillaDetalle.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            Controls.Add(grillaDetalle);

            btnAgregarLinea = new Button { Text = "+ Agregar línea", Location = new Point(12, 464), Size = new Size(140, 32) };
            TemaAracnido.EstilizarBotonPrimario(btnAgregarLinea);
            btnAgregarLinea.Click += (s, e) => { grillaDetalle.Rows.Add(); };
            Controls.Add(btnAgregarLinea);

            // ---- Totales ----
            lblSubtotal = CrearLabelTotal("Subtotal: $0.00", 620, 464);
            lblImpuesto = CrearLabelTotal("Impuesto (15%): $0.00", 620, 490);
            lblTotal = CrearLabelTotal("TOTAL: $0.00", 620, 516);
            lblTotal.Font = new Font("Segoe UI Semibold", 12f, FontStyle.Bold);
            Controls.Add(lblSubtotal);
            Controls.Add(lblImpuesto);
            Controls.Add(lblTotal);

            // ---- Acciones ----
            btnGuardar = CrearBotonAccion("Guardar", 12, 560);
            btnGuardar.Click += BtnGuardar_Click;
            btnConfirmar = CrearBotonAccion("Confirmar", 166, 560);
            btnConfirmar.Click += BtnConfirmar_Click;
            btnCancelarReserva = CrearBotonAccion("Cancelar reserva", 320, 560);
            btnCancelarReserva.Click += BtnCancelarReserva_Click;
            btnAnalizarIA = CrearBotonAccion("Analizar con IA", 494, 560);
            btnAnalizarIA.Click += (s, e) => MessageBox.Show(
                "Pendiente: conectar AnalisisReservaServicio (Responses API). Ver README.",
                "Análisis IA", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Controls.Add(btnGuardar);
            Controls.Add(btnConfirmar);
            Controls.Add(btnCancelarReserva);
            Controls.Add(btnAnalizarIA);

            lblMensaje = new Label
            {
                Location = new Point(12, 600), Size = new Size(940, 24),
                ForeColor = TemaAracnido.RojoViudaNegraHover
            };
            Controls.Add(lblMensaje);

            ResumeLayout(false);
        }

        private static Label CrearEtiqueta(string texto, int x, int y) => new Label
        {
            Text = texto, ForeColor = TemaAracnido.TextoSecundario, Font = new Font("Segoe UI", 8f),
            Location = new Point(x, y), AutoSize = true
        };

        private static ComboBox CrearCombo(int x, int y, int ancho) => new ComboBox
        {
            Location = new Point(x, y), Size = new Size(ancho, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = TemaAracnido.FondoPanel, ForeColor = TemaAracnido.TextoPrincipal
        };

        private static NumericUpDown CrearNumeric(int x, int y, int ancho, int min, int max, int valor) => new NumericUpDown
        {
            Location = new Point(x, y), Size = new Size(ancho, 26),
            Minimum = min, Maximum = max, Value = valor,
            BackColor = TemaAracnido.FondoPanel, ForeColor = TemaAracnido.TextoPrincipal
        };

        private static Label CrearLabelTotal(string texto, int x, int y) => new Label
        {
            Text = texto, ForeColor = TemaAracnido.TextoPrincipal, Font = new Font("Segoe UI", 10f),
            Location = new Point(x, y), Size = new Size(320, 24), TextAlign = ContentAlignment.MiddleRight
        };

        private static Button CrearBotonAccion(string texto, int x, int y)
        {
            var boton = new Button { Text = texto, Location = new Point(x, y), Size = new Size(148, 34) };
            TemaAracnido.EstilizarBotonPrimario(boton);
            return boton;
        }

        private void ConfigurarColumnasGrilla()
        {
            grillaDetalle.Columns.Clear();

            var colRecurso = new DataGridViewComboBoxColumn
            {
                Name = "IdRecurso", HeaderText = "Recurso", DisplayMember = "Nombre", ValueMember = "IdRecurso", Width = 220
            };
            grillaDetalle.Columns.Add(colRecurso);
            grillaDetalle.Columns.Add(new DataGridViewTextBoxColumn { Name = "Cantidad", HeaderText = "Cantidad" });
            grillaDetalle.Columns.Add(new DataGridViewTextBoxColumn { Name = "PrecioUnitario", HeaderText = "Precio unit." });
            grillaDetalle.Columns.Add(new DataGridViewTextBoxColumn { Name = "PorcentajeDescuento", HeaderText = "Desc. línea %" });
            grillaDetalle.Columns.Add(new DataGridViewTextBoxColumn { Name = "SubtotalLinea", HeaderText = "Subtotal línea", ReadOnly = true });
        }

        private async Task CargarDatosIniciales()
        {
            btnGuardar.Enabled = false;
            try
            {
                var clientes = await _catalogoRepositorio.ListarClientesActivosAsync(CancellationToken.None);
                var salones = await _catalogoRepositorio.ListarSalonesActivosAsync(CancellationToken.None);
                var recursos = await _catalogoRepositorio.ListarRecursosActivosAsync(CancellationToken.None);

                _salones = salones;
                _recursos = recursos;

                cboCliente.DataSource = clientes;
                cboCliente.DisplayMember = nameof(ClienteResumen.Nombres);
                cboCliente.ValueMember = nameof(ClienteResumen.IdCliente);

                cboSalon.DataSource = salones;
                cboSalon.DisplayMember = nameof(SalonResumen.Nombre);
                cboSalon.ValueMember = nameof(SalonResumen.IdSalon);

                var colRecurso = (DataGridViewComboBoxColumn)grillaDetalle.Columns["IdRecurso"]!;
                colRecurso.DataSource = recursos;
                colRecurso.DisplayMember = nameof(RecursoResumen.Nombre);
                colRecurso.ValueMember = nameof(RecursoResumen.IdRecurso);

                if (_idReservaActual.HasValue)
                    await CargarReservaExistente(_idReservaActual.Value);

                RecalcularTotales();
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudieron cargar los catálogos. Verifique la conexión.";
            }
            finally
            {
                btnGuardar.Enabled = true;
            }
        }

        private async Task CargarReservaExistente(int idReserva)
        {
            var reserva = await _reservaRepositorio.ObtenerPorIdAsync(idReserva, CancellationToken.None);
            if (reserva is null) return;

            _estadoActual = reserva.Estado;
            lblEstado.Text = reserva.Estado.ToString();
            cboCliente.SelectedValue = reserva.IdCliente;
            cboSalon.SelectedValue = reserva.IdSalon;
            dtpFecha.Value = reserva.FechaEvento.ToDateTime(TimeOnly.MinValue);
            numHoraInicio.Value = reserva.HoraInicio.Hour;
            numHoraFin.Value = reserva.HoraFin.Hour;
            numInvitados.Value = reserva.NumeroInvitados;
            numDescuentoGlobal.Value = reserva.DescuentoGlobal;
            txtObservacion.Text = reserva.Observacion ?? string.Empty;

            grillaDetalle.Rows.Clear();
            foreach (var d in reserva.Detalles)
            {
                grillaDetalle.Rows.Add(d.IdRecurso, d.Cantidad, d.PrecioUnitario, d.PorcentajeDescuento, d.SubtotalLinea);
            }

            bool esEditable = reserva.Estado == EstadoReserva.BORRADOR;
            cboCliente.Enabled = cboSalon.Enabled = dtpFecha.Enabled = numHoraInicio.Enabled =
                numHoraFin.Enabled = numInvitados.Enabled = grillaDetalle.Enabled = esEditable;
            btnGuardar.Enabled = esEditable;
            btnConfirmar.Enabled = esEditable;
            btnCancelarReserva.Enabled = reserva.Estado is EstadoReserva.BORRADOR or EstadoReserva.CONFIRMADA;
        }

        /// <summary>
        /// Recalcula subtotal/impuesto/total EN LA INTERFAZ, con la misma
        /// fórmula que usa evt.sp_Reserva_Guardar. Es solo una vista previa:
        /// el valor persistido y definitivo siempre lo calcula SQL Server.
        /// </summary>
        private void RecalcularTotales()
        {
            decimal tarifaBase = 0;
            if (cboSalon.SelectedValue is int idSalon)
                tarifaBase = _salones.FirstOrDefault(s => s.IdSalon == idSalon)?.TarifaBase ?? 0;

            decimal sumaLineas = 0;
            foreach (DataGridViewRow fila in grillaDetalle.Rows)
            {
                if (fila.IsNewRow) continue;
                decimal cantidad = ParseDecimalSeguro(fila.Cells["Cantidad"].Value);
                decimal precio = ParseDecimalSeguro(fila.Cells["PrecioUnitario"].Value);
                decimal descLinea = ParseDecimalSeguro(fila.Cells["PorcentajeDescuento"].Value);
                decimal subtotalLinea = cantidad * precio * (1 - descLinea / 100m);
                fila.Cells["SubtotalLinea"].Value = subtotalLinea.ToString("F2");
                sumaLineas += subtotalLinea;
            }

            decimal subtotalBase = tarifaBase + sumaLineas;
            decimal descuentoGlobal = numDescuentoGlobal.Value;
            decimal baseNeta = subtotalBase * (1 - descuentoGlobal / 100m);
            decimal impuesto = baseNeta * 0.15m;
            decimal total = baseNeta + impuesto;

            lblSubtotal.Text = $"Subtotal: ${subtotalBase:F2}";
            lblImpuesto.Text = $"Impuesto (15%): ${impuesto:F2}";
            lblTotal.Text = $"TOTAL: ${total:F2}";
        }

        private static decimal ParseDecimalSeguro(object? valor) =>
            decimal.TryParse(valor?.ToString(), out var d) ? d : 0m;

        private List<DetalleGuardar>? RecolectarDetalle()
        {
            var lista = new List<DetalleGuardar>();
            foreach (DataGridViewRow fila in grillaDetalle.Rows)
            {
                if (fila.IsNewRow) continue;
                if (fila.Cells["IdRecurso"].Value is not int idRecurso)
                {
                    lblMensaje.Text = "Seleccione un recurso válido en cada línea.";
                    return null;
                }
                lista.Add(new DetalleGuardar(
                    idRecurso,
                    (int)ParseDecimalSeguro(fila.Cells["Cantidad"].Value),
                    ParseDecimalSeguro(fila.Cells["PrecioUnitario"].Value),
                    ParseDecimalSeguro(fila.Cells["PorcentajeDescuento"].Value)));
            }
            if (lista.Count == 0)
            {
                lblMensaje.Text = "La reserva debe contener al menos un detalle.";
                return null;
            }
            return lista;
        }

        private async void BtnGuardar_Click(object? sender, EventArgs e)
        {
            lblMensaje.ForeColor = TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = string.Empty;

            if (cboCliente.SelectedValue is not int idCliente || cboSalon.SelectedValue is not int idSalon)
            {
                lblMensaje.Text = "Seleccione cliente y salón.";
                return;
            }
            var detalle = RecolectarDetalle();
            if (detalle is null) return;

            var solicitud = new ReservaGuardarSolicitud(
                _idReservaActual, idCliente, idSalon,
                DateOnly.FromDateTime(dtpFecha.Value),
                new TimeOnly((int)numHoraInicio.Value, 0),
                new TimeOnly((int)numHoraFin.Value, 0),
                (int)numInvitados.Value,
                numDescuentoGlobal.Value,
                string.IsNullOrWhiteSpace(txtObservacion.Text) ? null : txtObservacion.Text,
                _usuarioActual.NombreUsuario,
                detalle);

            btnGuardar.Enabled = false;
            try
            {
                var resultado = await _reservaRepositorio.GuardarAsync(solicitud, CancellationToken.None);
                if (!resultado.Exitoso)
                {
                    lblMensaje.Text = resultado.Mensaje;
                    return;
                }
                _idReservaActual = resultado.IdReserva;
                lblMensaje.ForeColor = TemaAracnido.TextoSecundario;
                lblMensaje.Text = $"Guardado. Código: {resultado.Codigo}";
                Text = $"Reserva {resultado.Codigo} — SmartEvent AI";
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo guardar. Verifique la conexión e intente nuevamente.";
            }
            finally
            {
                btnGuardar.Enabled = true;
            }
        }

        private async void BtnConfirmar_Click(object? sender, EventArgs e)
        {
            if (_idReservaActual is null)
            {
                lblMensaje.Text = "Guarde la reserva antes de confirmarla.";
                return;
            }
            await CambiarEstado(EstadoReserva.CONFIRMADA, motivo: null);
        }

        private async void BtnCancelarReserva_Click(object? sender, EventArgs e)
        {
            if (_idReservaActual is null)
            {
                lblMensaje.Text = "No hay una reserva guardada para cancelar.";
                return;
            }

            using var frmMotivo = new Form
            {
                Text = "Motivo de cancelación", Size = new Size(420, 200),
                StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false
            };
            TemaAracnido.AplicarFormularioBase(frmMotivo);
            var txt = new TextBox { Multiline = true, Location = new Point(12, 12), Size = new Size(380, 90) };
            TemaAracnido.EstilizarCampoTexto(txt);
            var btnOk = new Button { Text = "Cancelar reserva", Location = new Point(12, 112), Size = new Size(180, 34), DialogResult = DialogResult.OK };
            TemaAracnido.EstilizarBotonPrimario(btnOk);
            frmMotivo.Controls.Add(txt);
            frmMotivo.Controls.Add(btnOk);
            frmMotivo.AcceptButton = btnOk;

            if (frmMotivo.ShowDialog(this) != DialogResult.OK) return;
            if (txt.Text.Trim().Length < 20)
            {
                lblMensaje.Text = "El motivo de cancelación debe tener al menos 20 caracteres.";
                return;
            }

            await CambiarEstado(EstadoReserva.CANCELADA, txt.Text.Trim());
        }

        private async Task CambiarEstado(EstadoReserva nuevoEstado, string? motivo)
        {
            lblMensaje.ForeColor = TemaAracnido.RojoViudaNegraHover;
            lblMensaje.Text = string.Empty;
            try
            {
                var resultado = await _reservaRepositorio.CambiarEstadoAsync(
                    _idReservaActual!.Value, nuevoEstado, _usuarioActual.NombreUsuario, motivo, CancellationToken.None);

                lblMensaje.ForeColor = resultado.Exitoso ? TemaAracnido.TextoSecundario : TemaAracnido.RojoViudaNegraHover;
                lblMensaje.Text = resultado.Mensaje;

                if (resultado.Exitoso)
                {
                    await CargarReservaExistente(_idReservaActual.Value);
                    await EnviarCorreoNotificacion(nuevoEstado);
                }
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo actualizar el estado. Verifique la conexión.";
            }
        }

        /// <summary>Envía la notificación HTML de confirmación/cancelación. Nunca bloquea el flujo si falla.</summary>
        private async Task EnviarCorreoNotificacion(EstadoReserva nuevoEstado)
        {
            if (cboCliente.SelectedItem is not ClienteResumen cliente) return;
            if (nuevoEstado is not (EstadoReserva.CONFIRMADA or EstadoReserva.CANCELADA)) return;

            string asunto = nuevoEstado == EstadoReserva.CONFIRMADA
                ? $"Reserva confirmada — {Text}"
                : $"Reserva cancelada — {Text}";
            string titulo = nuevoEstado == EstadoReserva.CONFIRMADA ? "Tu reserva fue confirmada" : "Tu reserva fue cancelada";
            string cuerpo = nuevoEstado == EstadoReserva.CONFIRMADA
                ? $"Hola {cliente.Nombres}, tu reserva para el {dtpFecha.Value:dd/MM/yyyy} ha sido confirmada."
                : $"Hola {cliente.Nombres}, tu reserva para el {dtpFecha.Value:dd/MM/yyyy} ha sido cancelada.";

            var resultadoCorreo = await _correoServicio.EnviarNotificacionReservaAsync(
                _idReservaActual!.Value, cliente.Email, asunto,
                Integraciones.Correo.CorreoServicio.ConstruirCuerpoHtml(titulo, cuerpo),
                CancellationToken.None);

            // Informativo, sin bloquear: el estado de la reserva ya se guardó
            // correctamente aunque el correo falle (queda registrado en com.CorreoEnviado).
            lblMensaje.Text += resultadoCorreo.Exitoso ? "  ·  Correo enviado." : "  ·  No se pudo enviar el correo (ver auditoría).";
        }
    }
}
