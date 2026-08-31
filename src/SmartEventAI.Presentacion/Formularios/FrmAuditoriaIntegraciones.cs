using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using SmartEventAI.Aplicacion.Servicios;
using SmartEventAI.Presentacion.Tema;

namespace SmartEventAI.Presentacion.Formularios
{
    /// <summary>
    /// FrmAuditoriaIntegraciones — historial de com.CorreoEnviado y
    /// evt.AnalisisIA, de solo lectura. Visible solo para ADMINISTRADOR
    /// (el control de acceso se aplica en FrmPrincipal, que es quien
    /// decide si mostrar la opción de menú).
    /// </summary>
    public partial class FrmAuditoriaIntegraciones : Form
    {
        private readonly IAuditoriaRepositorio _auditoriaRepositorio;

        private TabControl tabs = null!;
        private DataGridView grillaCorreos = null!;
        private DataGridView grillaAnalisis = null!;
        private Button btnActualizar = null!;
        private Label lblMensaje = null!;

        public FrmAuditoriaIntegraciones(IAuditoriaRepositorio auditoriaRepositorio)
        {
            _auditoriaRepositorio = auditoriaRepositorio;
            InitializeComponent();
            Load += async (s, e) => await CargarDatos();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            Text = "Auditoría — Correos y Análisis IA";
            Size = new Size(880, 560);
            TemaAracnido.AplicarFormularioBase(this);

            btnActualizar = new Button { Text = "Actualizar", Location = new Point(12, 12), Size = new Size(120, 32) };
            TemaAracnido.EstilizarBotonPrimario(btnActualizar);
            btnActualizar.Click += async (s, e) => await CargarDatos();
            Controls.Add(btnActualizar);

            tabs = new TabControl { Location = new Point(12, 54), Size = new Size(840, 420) };

            var pestanaCorreos = new TabPage("Correos enviados") { BackColor = TemaAracnido.FondoObsidiana };
            grillaCorreos = CrearGrilla();
            grillaCorreos.Columns.Add("IdCorreo", "ID");
            grillaCorreos.Columns.Add("IdReserva", "Reserva");
            grillaCorreos.Columns.Add("Destinatario", "Destinatario");
            grillaCorreos.Columns.Add("Asunto", "Asunto");
            grillaCorreos.Columns.Add("FechaIntento", "Fecha");
            grillaCorreos.Columns.Add("Estado", "Estado");
            grillaCorreos.Columns.Add("Error", "Error");
            pestanaCorreos.Controls.Add(grillaCorreos);
            tabs.TabPages.Add(pestanaCorreos);

            var pestanaAnalisis = new TabPage("Análisis IA") { BackColor = TemaAracnido.FondoObsidiana };
            grillaAnalisis = CrearGrilla();
            grillaAnalisis.Columns.Add("IdAnalisis", "ID");
            grillaAnalisis.Columns.Add("IdReserva", "Reserva");
            grillaAnalisis.Columns.Add("Modelo", "Modelo");
            grillaAnalisis.Columns.Add("NivelRiesgo", "Riesgo");
            grillaAnalisis.Columns.Add("Exitoso", "Éxito");
            grillaAnalisis.Columns.Add("Fecha", "Fecha");
            pestanaAnalisis.Controls.Add(grillaAnalisis);
            var lblVacioIA = new Label
            {
                Text = "Sin registros todavía: se llenará cuando se conecte AnalisisReservaServicio con una clave de OpenAI real.",
                ForeColor = TemaAracnido.TextoSecundario, Location = new Point(10, 8), AutoSize = true,
                Font = new Font("Segoe UI", 8f, FontStyle.Italic)
            };
            pestanaAnalisis.Controls.Add(lblVacioIA);
            grillaAnalisis.Location = new Point(10, 30);
            tabs.TabPages.Add(pestanaAnalisis);

            Controls.Add(tabs);

            lblMensaje = new Label { Location = new Point(12, 482), Size = new Size(840, 24), ForeColor = TemaAracnido.TextoSecundario };
            Controls.Add(lblMensaje);

            ResumeLayout(false);
        }

        private static DataGridView CrearGrilla()
        {
            var grilla = new DataGridView
            {
                Location = new Point(10, 10), Size = new Size(810, 370),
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

        private async System.Threading.Tasks.Task CargarDatos()
        {
            btnActualizar.Enabled = false;
            lblMensaje.Text = "Cargando...";
            try
            {
                grillaCorreos.Rows.Clear();
                foreach (var c in await _auditoriaRepositorio.ListarCorreosRecientesAsync(200, CancellationToken.None))
                {
                    grillaCorreos.Rows.Add(c.IdCorreo, c.IdReserva, c.Destinatario, c.Asunto,
                        c.FechaIntento.ToString("dd/MM/yyyy HH:mm"), c.Estado, c.Error ?? string.Empty);
                }

                grillaAnalisis.Rows.Clear();
                foreach (var a in await _auditoriaRepositorio.ListarAnalisisRecientesAsync(200, CancellationToken.None))
                {
                    grillaAnalisis.Rows.Add(a.IdAnalisis, a.IdReserva, a.Modelo, a.NivelRiesgo ?? "-",
                        a.Exitoso ? "Sí" : "No", a.Fecha.ToString("dd/MM/yyyy HH:mm"));
                }

                lblMensaje.Text = $"{grillaCorreos.Rows.Count} correo(s) · {grillaAnalisis.Rows.Count} análisis IA.";
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo cargar la auditoría. Verifique la conexión.";
            }
            finally
            {
                btnActualizar.Enabled = true;
            }
        }
    }
}
