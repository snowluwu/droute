using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Droute.Ui
{
    [DefaultProperty(nameof(Items))]
    [DefaultEvent(nameof(SelectedIndexChanged))]
    [ToolboxItem(true)]
    public class DrDropDown : ComboBox
    {
        private Color borderColor = DrPalette.ColorOf(DrPalette.Outline);
        private Color hoverBorderColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color focusColor = DrPalette.ColorOf(DrPalette.Accent);
        private Color selectedItemColor = ColorTranslator.FromHtml("#3B4058");
        private Color disabledBackColor = DrPalette.ColorOf(DrPalette.Content);
        private Color disabledTextColor = ColorTranslator.FromHtml("#A9ADBA");
        private Color disabledBorderColor = ColorTranslator.FromHtml("#535764");
        private bool hovered;
        private int rowHeight = 32;

        public DrDropDown()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            BackColor = DrPalette.ColorOf(DrPalette.Card);
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            UpdateItemHeight();
        }

        [Category("Drop-down Layout")]
        [DefaultValue(32)]
        [Description("Minimum item height in logical pixels.")]
        public int RowHeight
        {
            get => rowHeight;
            set
            {
                if (value < 16) throw new ArgumentOutOfRangeException(nameof(value));
                rowHeight = value;
                UpdateItemHeight();
            }
        }

        [Category("Drop-down Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Outline)]
        public Color BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color HoverBorderColor { get => hoverBorderColor; set => SetColor(ref hoverBorderColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), "#3B4058")]
        public Color SelectedItemColor { get => selectedItemColor; set => SetColor(ref selectedItemColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), DrPalette.Content)]
        public Color DisabledBackColor { get => disabledBackColor; set => SetColor(ref disabledBackColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), "#A9ADBA")]
        public Color DisabledTextColor { get => disabledTextColor; set => SetColor(ref disabledTextColor, value); }

        [Category("Drop-down States")]
        [DefaultValue(typeof(Color), "#535764")]
        public Color DisabledBorderColor { get => disabledBorderColor; set => SetColor(ref disabledBorderColor, value); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (DropDownStyle != ComboBoxStyle.DropDownList || DrawMode == DrawMode.Normal)
            {
                base.OnPaint(e);
                return;
            }

            var bounds = ClientRectangle;
            if (bounds.Width < 2 || bounds.Height < 2)
                return;

            Color text = Enabled ? ForeColor : DisabledTextColor;
            Color border = !Enabled ? DisabledBorderColor : Focused || DroppedDown ? FocusColor
                : hovered ? HoverBorderColor : BorderColor;
            using (var fill = new SolidBrush(Enabled ? BackColor : DisabledBackColor))
                e.Graphics.FillRectangle(fill, bounds);

            using (var pen = new Pen(border))
                e.Graphics.DrawRectangle(pen, 0, 0, bounds.Width - 1, bounds.Height - 1);

            int inset = LogicalToDeviceUnits(10);
            int arrowWidth = Math.Min(LogicalToDeviceUnits(32), bounds.Width);
            bool rtl = RightToLeft == RightToLeft.Yes;
            var textBounds = Rectangle.FromLTRB(rtl ? arrowWidth : inset, 1,
                bounds.Width - (rtl ? inset : arrowWidth), bounds.Height - 1);
            int displayIndex = SelectedIndex;
            if (displayIndex < 0 && Items.Count > 0 &&
                (Site?.DesignMode == true || LicenseManager.UsageMode == LicenseUsageMode.Designtime))
                displayIndex = 0;

            string label = displayIndex >= 0 ? GetItemText(Items[displayIndex]) : string.Empty;
            DrawLabel(e.Graphics, textBounds, label, text);
            DrawChevron(e.Graphics, rtl ? arrowWidth / 2 : bounds.Right - arrowWidth / 2, bounds.Height / 2, text);
            base.OnPaint(e);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index >= 0 && e.Index < Items.Count)
            {
                bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
                bool selected = !edit && (e.State & DrawItemState.Selected) != 0;
                using (var fill = new SolidBrush(selected ? SelectedItemColor : Enabled ? BackColor : DisabledBackColor))
                    e.Graphics.FillRectangle(fill, e.Bounds);

                var textBounds = e.Bounds;
                textBounds.Inflate(-LogicalToDeviceUnits(10), 0);
                DrawLabel(e.Graphics, textBounds, GetItemText(Items[e.Index]), Enabled ? ForeColor : DisabledTextColor);
            }
            base.OnDrawItem(e);
        }

        protected override void OnDropDownStyleChanged(EventArgs e)
        {
            base.OnDropDownStyleChanged(e);
            SetStyle(ControlStyles.UserPaint, DropDownStyle == ComboBoxStyle.DropDownList);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateItemHeight();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateItemHeight();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnDropDown(EventArgs e) { base.OnDropDown(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }

        private void DrawLabel(Graphics graphics, Rectangle bounds, string text, Color color)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
            if (RightToLeft == RightToLeft.Yes)
                flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            TextRenderer.DrawText(graphics, text, Font, bounds, color, flags);
        }

        private void DrawChevron(Graphics graphics, int x, int y, Color color)
        {
            int halfWidth = LogicalToDeviceUnits(4);
            int halfHeight = LogicalToDeviceUnits(2);
            if (DroppedDown)
                halfHeight = -halfHeight;
            var state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(color, LogicalToDeviceUnits(1)))
                    graphics.DrawLines(pen, new[]
                    {
                        new Point(x - halfWidth, y - halfHeight),
                        new Point(x, y + halfHeight),
                        new Point(x + halfWidth, y - halfHeight)
                    });
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private void UpdateItemHeight()
        {
            ItemHeight = Math.Max(LogicalToDeviceUnits(RowHeight), Font.Height + LogicalToDeviceUnits(8));
            Invalidate();
        }

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            Invalidate();
        }
    }
}
