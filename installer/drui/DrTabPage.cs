using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Droute.Ui
{
    [ToolboxItem(false)]
    public class DrTabPage : TabPage
    {
        private Image image;

        public DrTabPage()
        {
            UseVisualStyleBackColor = false;
            BackColor = DrPalette.ColorOf(DrPalette.Content);
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
        }

        [Category("Sidebar Appearance")]
        [DefaultValue(null)]
        [Description("Image displayed beside this page's label in the sidebar.")]
        public Image Image
        {
            get => image;
            set
            {
                if (ReferenceEquals(image, value))
                    return;

                image = value;
                if (Parent is DrTabControl sidebar)
                    sidebar.Invalidate();
            }
        }
    }
}
