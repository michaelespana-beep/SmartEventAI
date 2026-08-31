using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SmartEventAI.Presentacion.Tema
{
    /// <summary>
    /// Identidad visual "Aracnido" de SmartEvent AI, estilo "Spidey":
    /// fondo claro y limpio, hilos de telaraña azul-tinta y acentos rojo
    /// vivo — llamativo y de alto contraste, en vez de un tema oscuro.
    /// Se usa como capa decorativa sobre un Panel de fondo en cada
    /// formulario; no reemplaza los controles WinForms estándar.
    /// </summary>
    public static class TemaAracnido
    {
        public static readonly Color FondoObsidiana   = Color.FromArgb(226, 233, 248); // fondo general azul muy claro
        public static readonly Color FondoPanel       = Color.White;                    // tarjetas / paneles
        public static readonly Color HiloTelarana     = Color.FromArgb(30, 64, 150);    // azul "traje" para los hilos
        public static readonly Color HiloTelaranaSuave = Color.FromArgb(190, 205, 235); // azul claro para hilos suaves
        public static readonly Color RojoViudaNegra   = Color.FromArgb(214, 20, 45);    // rojo Spidey (acento principal)
        public static readonly Color RojoViudaNegraHover = Color.FromArgb(240, 60, 80);
        public static readonly Color TextoPrincipal   = Color.FromArgb(20, 24, 38);     // casi negro, alto contraste
        public static readonly Color TextoSecundario  = Color.FromArgb(90, 100, 125);
        public static readonly Font FuenteTitulo   = new Font("Segoe UI Semibold", 20f, FontStyle.Bold);
        public static readonly Font FuenteSubtitulo = new Font("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font FuenteBase     = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        /// <summary>
        /// Dibuja una telaraña radial sutil desde una esquina, pensada como
        /// fondo decorativo (evento Paint de un Panel/Form).
        /// </summary>
        public static void DibujarTelarana(Graphics g, Rectangle area, Point origen, int radios = 7, int aros = 5)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var plumaHilo = new Pen(HiloTelaranaSuave, 1f);
            using var plumaHiloFuerte = new Pen(HiloTelarana, 1.2f);

            double radioMax = Math.Sqrt(area.Width * area.Width + area.Height * area.Height);

            // Radios (líneas rectas desde el origen)
            for (int i = 0; i < radios; i++)
            {
                double angulo = (Math.PI / 2) * (i / (double)(radios - 1)) - Math.PI; // abanico de 90°
                float x = origen.X + (float)(radioMax * Math.Cos(angulo));
                float y = origen.Y + (float)(radioMax * Math.Sin(angulo));
                g.DrawLine(plumaHilo, origen, new PointF(x, y));
            }

            // Aros concéntricos (arcos, no círculos completos, para look de rincón)
            for (int a = 1; a <= aros; a++)
            {
                float r = (float)(radioMax * a / (aros + 1.0));
                var rect = new RectangleF(origen.X - r, origen.Y - r, r * 2, r * 2);
                g.DrawArc(a % 2 == 0 ? plumaHiloFuerte : plumaHilo, rect, -90, 90);
            }
        }

        /// <summary>Dibuja un pequeño glifo de araña (cuerpo + 8 patas) en un punto dado.</summary>
        public static void DibujarArana(Graphics g, PointF centro, float escala, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pluma = new Pen(color, 1.4f * escala);
            using var pincel = new SolidBrush(color);

            float cuerpoR = 4f * escala;
            g.FillEllipse(pincel, centro.X - cuerpoR, centro.Y - cuerpoR * 1.6f, cuerpoR * 2, cuerpoR * 2.6f);
            g.FillEllipse(pincel, centro.X - cuerpoR * 0.7f, centro.Y - cuerpoR * 2.6f, cuerpoR * 1.4f, cuerpoR * 1.4f);

            for (int lado = -1; lado <= 1; lado += 2)
            {
                for (int pata = 0; pata < 4; pata++)
                {
                    float baseY = centro.Y - cuerpoR * 0.6f + pata * cuerpoR * 0.7f;
                    var p1 = new PointF(centro.X, baseY);
                    var p2 = new PointF(centro.X + lado * cuerpoR * 3.2f, baseY - cuerpoR * (1.2f - pata * 0.3f));
                    var p3 = new PointF(centro.X + lado * cuerpoR * 5.5f, baseY + cuerpoR * (0.5f + pata * 0.6f));
                    g.DrawBezier(pluma, p1, p2, p2, p3);
                }
            }
        }

        public static void EstilizarBotonPrimario(Button boton)
        {
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.BackColor = RojoViudaNegra;
            boton.ForeColor = Color.White;
            boton.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            boton.Cursor = Cursors.Hand;
            boton.MouseEnter += (s, e) => boton.BackColor = RojoViudaNegraHover;
            boton.MouseLeave += (s, e) => boton.BackColor = RojoViudaNegra;
        }

        public static void EstilizarCampoTexto(TextBox campo)
        {
            campo.BorderStyle = BorderStyle.FixedSingle;
            campo.BackColor = FondoPanel;
            campo.ForeColor = TextoPrincipal;
            campo.Font = FuenteBase;
        }

        public static void AplicarFormularioBase(Form formulario)
        {
            formulario.BackColor = FondoObsidiana;
            formulario.Font = FuenteBase;
            formulario.ForeColor = TextoPrincipal;
        }
    }
}
