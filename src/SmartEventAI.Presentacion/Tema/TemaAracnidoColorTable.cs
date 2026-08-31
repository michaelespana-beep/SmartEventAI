using System.Windows.Forms;

namespace SmartEventAI.Presentacion.Tema
{
    /// <summary>Aplica la paleta arácnida a MenuStrip/ToolStrip vía ToolStripProfessionalRenderer.</summary>
    public class TemaAracnidoColorTable : ProfessionalColorTable
    {
        public override System.Drawing.Color MenuItemSelected => TemaAracnido.RojoViudaNegra;
        public override System.Drawing.Color MenuItemSelectedGradientBegin => TemaAracnido.RojoViudaNegra;
        public override System.Drawing.Color MenuItemSelectedGradientEnd => TemaAracnido.RojoViudaNegra;
        public override System.Drawing.Color MenuItemBorder => TemaAracnido.RojoViudaNegraHover;
        public override System.Drawing.Color MenuBorder => TemaAracnido.HiloTelarana;
        public override System.Drawing.Color ToolStripDropDownBackground => TemaAracnido.FondoPanel;
        public override System.Drawing.Color ImageMarginGradientBegin => TemaAracnido.FondoPanel;
        public override System.Drawing.Color ImageMarginGradientMiddle => TemaAracnido.FondoPanel;
        public override System.Drawing.Color ImageMarginGradientEnd => TemaAracnido.FondoPanel;
        public override System.Drawing.Color MenuStripGradientBegin => TemaAracnido.FondoPanel;
        public override System.Drawing.Color MenuStripGradientEnd => TemaAracnido.FondoPanel;
    }
}
