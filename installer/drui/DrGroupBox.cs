using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Droute.Ui
{
    [DefaultProperty(nameof(Text))]
    [ToolboxItem(true)]
    public class DrGroupBox : GroupBox
    {
        private static readonly Font DefaultTitleFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        private const TextFormatFlags TitleFlags = TextFormatFlags.SingleLine |
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;

        private Color panelColor = DrPalette.ColorOf(DrPalette.Card);
        private Color panelBorderColor = Color.Transparent;
        private Font titleFont;
        private int titleSpacing = 12;

        public DrGroupBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
            Padding = DefaultPadding;
        }

        protected override Size DefaultSize => new Size(360, 160);
        protected override Padding DefaultPadding => new Padding(12);

        [Category("Group Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Card)]
        [Description("Background color of the panel below the title.")]
        public Color PanelColor
        {
            get => panelColor;
            set { panelColor = value; Invalidate(true); }
        }

        [Category("Group Appearance")]
        [DefaultValue(typeof(Color), "Transparent")]
        [Description("Outline of the panel. Transparent disables the outline.")]
        public Color PanelBorderColor
        {
            get => panelBorderColor;
            set { panelBorderColor = value; Invalidate(); }
        }

        [Category("Group Appearance")]
        [DefaultValue(null)]
        [Description("Font of the heading. Empty uses Segoe UI Bold.")]
        public Font TitleFont
        {
            get => titleFont;
            set
            {
                titleFont = value;
                UpdateLayout();
            }
        }

        [Category("Group Layout")]
        [DefaultValue(12)]
        [Description("Space between the title and panel in logical pixels.")]
        public int TitleSpacing
        {
            get => titleSpacing;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                titleSpacing = value;
                UpdateLayout();
            }
        }

        public override Rectangle DisplayRectangle
        {
            get
            {
                var panel = PanelBounds;
                return new Rectangle(panel.Left + Padding.Left, panel.Top + Padding.Top,
                    Math.Max(0, panel.Width - Padding.Horizontal), Math.Max(0, panel.Height - Padding.Vertical));
            }
        }

        private Font HeadingFont => TitleFont ?? DefaultTitleFont;

        private int HeadingHeight => string.IsNullOrEmpty(Text) ? 0
            : (int)Math.Ceiling(HeadingFont.GetHeight(DeviceDpi));

        private Rectangle PanelBounds
        {
            get
            {
                int titleHeight = HeadingHeight;
                int top = titleHeight == 0 ? 0 : Math.Min(ClientSize.Height,
                    titleHeight + LogicalToDeviceUnits(TitleSpacing));
                return new Rectangle(0, top, ClientSize.Width, ClientSize.Height - top);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            DrawPanel(e.Graphics, PanelBounds);

            int height = HeadingHeight;
            if (height == 0 || ClientSize.Width == 0)
                return;

            var flags = TitleFlags;
            if (!ShowKeyboardCues)
                flags |= TextFormatFlags.HidePrefix;
            if (RightToLeft == RightToLeft.Yes)
                flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;

            TextRenderer.DrawText(e.Graphics, Text, HeadingFont,
                new Rectangle(0, 0, ClientSize.Width, height), Enabled ? ForeColor : DrPalette.ColorOf(DrPalette.MutedText), flags);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            UpdateLayout();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateLayout();
        }

        private void DrawPanel(Graphics graphics, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            float stroke = PanelBorderColor.A == 0 ? 0 : LogicalToDeviceUnits(1);
            var shape = (RectangleF)bounds;
            shape.Inflate(-stroke / 2, -stroke / 2);
            if (shape.Width <= 0 || shape.Height <= 0)
                return;

            using (var brush = new SolidBrush(PanelColor))
                graphics.FillRectangle(brush, shape);

            if (stroke > 0)
            {
                using (var pen = new Pen(PanelBorderColor, stroke))
                    graphics.DrawRectangle(pen, shape.X, shape.Y, shape.Width, shape.Height);
            }
        }

        private void UpdateLayout()
        {
            PerformLayout();
            Invalidate();
        }
    }
}
