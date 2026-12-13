using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Droute.Ui
{
    [DefaultProperty(nameof(TabPages))]
    [DefaultEvent(nameof(SelectedIndexChanged))]
    [ToolboxItem(true)]
    public class DrTabControl : TabControl
    {
        private static readonly Font DefaultMenuFont = new Font("Segoe UI", 9F);

        private int hoveredIndex = -1;
        private int pressedIndex = -1;
        private int menuWidth = 160;
        private int rowHeight = 42;
        private int iconSize = 16;
        private Font menuFont;
        private Color menuColor = DrPalette.ColorOf(DrPalette.Sidebar);
        private Color contentColor = DrPalette.ColorOf(DrPalette.Content);
        private Color textColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color activeTextColor = DrPalette.ColorOf(DrPalette.Text);
        private Color hoverColor = ColorTranslator.FromHtml("#343640");
        private Color pressedColor = ColorTranslator.FromHtml("#474B62");
        private Color selectedColor = ColorTranslator.FromHtml("#3B4058");
        private Color focusColor = DrPalette.ColorOf(DrPalette.Accent);

        public DrTabControl()
        {
            Alignment = TabAlignment.Left;
            Appearance = TabAppearance.Normal;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            SizeMode = TabSizeMode.Fixed;
            Multiline = true;
            UpdateItemSize();
        }

        [Category("Behavior")]
        // The WinForms designer persists the pages through Controls.
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Editor(typeof(DrTabPageCollectionEditor), typeof(UITypeEditor))]
        [MergableProperty(false)]
        public new TabPageCollection TabPages => base.TabPages;

        [Category("Sidebar Layout")]
        [DefaultValue(160)]
        public int MenuWidth
        {
            get => menuWidth;
            set
            {
                if (value < 48) throw new ArgumentOutOfRangeException(nameof(value));
                menuWidth = value;
                UpdateItemSize();
            }
        }

        [Category("Sidebar Layout")]
        [DefaultValue(42)]
        public int RowHeight
        {
            get => rowHeight;
            set
            {
                if (value < 24) throw new ArgumentOutOfRangeException(nameof(value));
                rowHeight = value;
                UpdateItemSize();
            }
        }

        [Category("Sidebar Layout")]
        [DefaultValue(16)]
        [Description("Maximum width and height of a sidebar image in logical pixels.")]
        public int IconSize
        {
            get => iconSize;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
                iconSize = value;
                Invalidate();
            }
        }

        [Category("Sidebar Appearance")]
        [DefaultValue(null)]
        [Description("Font used for menu labels. Leave empty to use Font or the default Segoe UI menu font.")]
        public Font MenuFont
        {
            get => menuFont;
            set { menuFont = value; Invalidate(); }
        }

        [Category("Sidebar Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Sidebar)]
        public Color MenuColor { get => menuColor; set => SetColor(ref menuColor, value); }

        [Category("Sidebar Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Content)]
        [Description("Color behind the pages. Pages can set their own BackColor.")]
        public Color ContentColor { get => contentColor; set => SetColor(ref contentColor, value); }

        [Category("Sidebar Appearance")]
        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color MenuTextColor { get => textColor; set => SetColor(ref textColor, value); }

        [Category("Sidebar States")]
        [DefaultValue(typeof(Color), DrPalette.Text)]
        public Color ActiveTextColor { get => activeTextColor; set => SetColor(ref activeTextColor, value); }

        [Category("Sidebar States")]
        [DefaultValue(typeof(Color), "#343640")]
        public Color HoverColor { get => hoverColor; set => SetColor(ref hoverColor, value); }

        [Category("Sidebar States")]
        [DefaultValue(typeof(Color), "#474B62")]
        public Color PressedColor { get => pressedColor; set => SetColor(ref pressedColor, value); }

        [Category("Sidebar States")]
        [DefaultValue(typeof(Color), "#3B4058")]
        public Color SelectedColor { get => selectedColor; set => SetColor(ref selectedColor, value); }

        [Category("Sidebar States")]
        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateItemSize();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var background = new SolidBrush(ContentColor))
                e.Graphics.FillRectangle(background, e.ClipRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintSidebar(e.Graphics);
            base.OnPaint(e);
        }

        private void PaintSidebar(Graphics graphics)
        {
            var bounds = new Rectangle(0, 0, Math.Max(0, DisplayRectangle.Left), Height);
            var state = graphics.Save();
            try
            {
                graphics.SetClip(bounds, CombineMode.Intersect);
                using (var background = new SolidBrush(MenuColor))
                    graphics.FillRectangle(background, bounds);

                for (int i = 0; i < TabCount; i++)
                    DrawMenuItem(graphics, i, GetTabRect(i));
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHoveredIndex(HitTest(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHoveredIndex(-1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                pressedIndex = HitTest(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            ClearPressedIndex();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            ClearPressedIndex();
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        private int HitTest(Point point)
        {
            for (int i = 0; i < TabCount; i++)
            {
                if (GetTabRect(i).Contains(point))
                    return i;
            }
            return -1;
        }

        private void DrawMenuItem(Graphics graphics, int index, Rectangle bounds)
        {
            bounds.Inflate(-ScalePixels(4), -ScalePixels(2));
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            bool selected = index == SelectedIndex;
            bool hovered = index == hoveredIndex;
            bool pressed = hovered && index == pressedIndex;
            var fill = pressed ? PressedColor : selected ? SelectedColor : hovered ? HoverColor : MenuColor;
            using (var background = new SolidBrush(fill))
                graphics.FillRectangle(background, bounds);

            var page = TabPages[index];
            bounds.Inflate(-ScalePixels(10), 0);
            Image image = GetPageImage(page);
            if (image != null && bounds.Width > 0)
            {
                int size = Math.Min(ScalePixels(IconSize), Math.Min(bounds.Width, bounds.Height));
                var iconBounds = new Rectangle(bounds.Left, bounds.Top + (bounds.Height - size) / 2, size, size);
                DrImageRenderer.DrawCentered(graphics, image, iconBounds);
                int offset = size + ScalePixels(8);
                bounds.X += offset;
                bounds.Width -= offset;
            }

            if (bounds.Width > 0)
                TextRenderer.DrawText(graphics, page.Text, MenuFont ?? (Font.Equals(DefaultFont) ? DefaultMenuFont : Font), bounds,
                    selected || hovered ? ActiveTextColor : MenuTextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (selected && !DesignMode && Focused && ShowFocusCues)
            {
                Rectangle focus = GetTabRect(index);
                focus.Inflate(-ScalePixels(5), -ScalePixels(3));
                using (var pen = new Pen(FocusColor))
                    graphics.DrawRectangle(pen, focus.X, focus.Y, focus.Width - 1, focus.Height - 1);
            }
        }

        private Image GetPageImage(TabPage page)
        {
            if (page is DrTabPage sidebarPage && sidebarPage.Image != null)
                return sidebarPage.Image;

            if (ImageList == null)
                return null;

            int index = string.IsNullOrEmpty(page.ImageKey)
                ? page.ImageIndex
                : ImageList.Images.IndexOfKey(page.ImageKey);
            return index >= 0 && index < ImageList.Images.Count ? ImageList.Images[index] : null;
        }

        private void UpdateItemSize()
        {
            // WinForms transposes the item dimensions when tabs are aligned vertically.
            ItemSize = new Size(ScalePixels(RowHeight), ScalePixels(MenuWidth));
            Invalidate();
        }

        private int ScalePixels(int value) => (int)Math.Round(value * (DeviceDpi / 96.0));

        private void SetHoveredIndex(int index)
        {
            if (hoveredIndex == index)
                return;
            hoveredIndex = index;
            Invalidate();
        }

        private void ClearPressedIndex()
        {
            if (pressedIndex < 0)
                return;
            pressedIndex = -1;
            Invalidate();
        }

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            Invalidate();
        }
    }
}
