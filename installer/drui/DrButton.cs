using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Droute.Ui
{
    public enum DrButtonVariant
    {
        Primary,
        Secondary
    }

    [DefaultEvent(nameof(Click))]
    [DefaultProperty(nameof(Text))]
    [ToolboxItem(true)]
    public class DrButton : Button
    {
        private static readonly Font DefaultButtonFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        private DrButtonVariant variant;
        private bool iconOnly;
        private int iconSize = 16;
        private Color normalColor, hoverColor, pressedColor, disabledColor;
        private Color textColor, disabledTextColor, borderColor, disabledBorderColor, focusColor;
        private bool hovered, mousePressed, keyboardPressed, isDefault;

        public DrButton()
        {
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = DefaultButtonFont;
        }

        protected override Size DefaultSize => new Size(116, 36);

        [Category("Discord Appearance")]
        [DefaultValue(DrButtonVariant.Primary)]
        [Description("Primary uses the accent palette. Secondary uses a neutral palette.")]
        public DrButtonVariant Variant
        {
            get => variant;
            set
            {
                if (!Enum.IsDefined(typeof(DrButtonVariant), value))
                    throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(DrButtonVariant));
                variant = value;
                Invalidate();
            }
        }

        [Category("Discord Appearance")]
        [DefaultValue(false)]
        [Description("Center the Image and hide the button label.")]
        public bool IconOnly
        {
            get => iconOnly;
            set { iconOnly = value; Invalidate(); }
        }

        [Category("Discord Appearance")]
        [DefaultValue(16)]
        [Description("Maximum icon width and height in logical pixels.")]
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

        [Category("Discord Appearance")]
        [DefaultValue(typeof(Color), "Empty")]
        [Description("Normal background. Empty uses the selected variant.")]
        public Color NormalColor { get => normalColor; set => SetColor(ref normalColor, value); }

        [Category("Discord Appearance")]
        [DefaultValue(typeof(Color), "Empty")]
        [Description("Normal text color. Empty uses the selected variant.")]
        public Color TextColor { get => textColor; set => SetColor(ref textColor, value); }

        [Category("Discord Appearance")]
        [DefaultValue(typeof(Color), "Empty")]
        [Description("Outline color. Use Transparent to suppress the outline.")]
        public Color BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color HoverColor { get => hoverColor; set => SetColor(ref hoverColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color PressedColor { get => pressedColor; set => SetColor(ref pressedColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color DisabledColor { get => disabledColor; set => SetColor(ref disabledColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color DisabledTextColor { get => disabledTextColor; set => SetColor(ref disabledTextColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        public Color DisabledBorderColor { get => disabledBorderColor; set => SetColor(ref disabledBorderColor, value); }

        [Category("Discord States")]
        [DefaultValue(typeof(Color), "Empty")]
        [Description("Outline used for keyboard focus and the default dialog button.")]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        public override void NotifyDefault(bool value)
        {
            base.NotifyDefault(value);
            isDefault = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            bool primary = Variant == DrButtonVariant.Primary;
            bool pressed = keyboardPressed || (mousePressed && hovered);
            Color fill = !Enabled ? OrDefault(DisabledColor, primary ? 0x313655 : 0x292B30)
                : pressed ? OrDefault(PressedColor, primary ? 0x3945BA : 0x30323A)
                : hovered ? OrDefault(HoverColor, primary ? 0x5562E8 : 0x494D58)
                : OrDefault(NormalColor, primary ? 0x4955D6 : 0x3B3E48);
            Color foreground = Enabled ? OrDefault(TextColor, primary ? 0xFFFFFF : 0xF2F3F5)
                : OrDefault(DisabledTextColor, 0xA9ADBA);

            using (var brush = new SolidBrush(fill))
                e.Graphics.FillRectangle(brush, ClientRectangle);

            Color border;
            if (!Enabled)
                border = OrDefault(DisabledBorderColor, primary ? 0x555B80 : 0x535764);
            else if ((Focused && ShowFocusCues) || isDefault)
                border = FocusColor.IsEmpty ? DrPalette.ColorOf(DrPalette.Accent) : FocusColor;
            else
                border = BorderColor.IsEmpty ? (primary ? Color.Transparent : DrPalette.ColorOf(DrPalette.Outline)) : BorderColor;

            if (border.A != 0 && Width > 0 && Height > 0)
            {
                using (var pen = new Pen(border))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            if (IconOnly || string.IsNullOrEmpty(Text))
            {
                DrawIcon(e.Graphics);
                return;
            }

            var textBounds = Rectangle.FromLTRB(Padding.Left + LogicalToDeviceUnits(6), Padding.Top,
                Width - Padding.Right - LogicalToDeviceUnits(6), Height - Padding.Bottom);
            if (textBounds.Width <= 0 || textBounds.Height <= 0)
                return;

            var flags = TextFlags(TextAlign) | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
            if (!UseMnemonic)
                flags |= TextFormatFlags.NoPrefix;
            else if (!ShowKeyboardCues)
                flags |= TextFormatFlags.HidePrefix;
            if (RightToLeft == RightToLeft.Yes)
                flags |= TextFormatFlags.RightToLeft;

            TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, foreground, flags);
        }

        private void DrawIcon(Graphics graphics)
        {
            var image = Image;
            if (image == null)
                return;

            var area = Rectangle.FromLTRB(Padding.Left + 1, Padding.Top + 1,
                Width - Padding.Right - 1, Height - Padding.Bottom - 1);
            int size = Math.Min(LogicalToDeviceUnits(IconSize), Math.Min(area.Width, area.Height));
            if (size <= 0)
                return;

            var bounds = new Rectangle(area.Left + (area.Width - size) / 2,
                area.Top + (area.Height - size) / 2, size, size);
            DrImageRenderer.DrawCentered(graphics, image, bounds);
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

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool inside = ClientRectangle.Contains(e.Location);
            if (hovered != inside)
            {
                hovered = inside;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Enabled && e.Button == MouseButtons.Left)
            {
                mousePressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                mousePressed = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                mousePressed = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && e.KeyData == Keys.Space)
            {
                keyboardPressed = true;
                Invalidate();
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                keyboardPressed = false;
                Invalidate();
            }
            base.OnKeyUp(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            keyboardPressed = false;
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
                hovered = mousePressed = keyboardPressed = false;
            base.OnEnabledChanged(e);
            Invalidate();
        }

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            Invalidate();
        }

        private static Color OrDefault(Color color, int rgb) => color.IsEmpty ? Rgb(rgb) : color;

        private static Color Rgb(int rgb) => Color.FromArgb(unchecked((int)0xFF000000) | rgb);

        private static TextFormatFlags TextFlags(ContentAlignment alignment)
        {
            switch (alignment)
            {
                case ContentAlignment.TopLeft: return TextFormatFlags.Top | TextFormatFlags.Left;
                case ContentAlignment.TopCenter: return TextFormatFlags.Top | TextFormatFlags.HorizontalCenter;
                case ContentAlignment.TopRight: return TextFormatFlags.Top | TextFormatFlags.Right;
                case ContentAlignment.MiddleLeft: return TextFormatFlags.VerticalCenter | TextFormatFlags.Left;
                case ContentAlignment.MiddleRight: return TextFormatFlags.VerticalCenter | TextFormatFlags.Right;
                case ContentAlignment.BottomLeft: return TextFormatFlags.Bottom | TextFormatFlags.Left;
                case ContentAlignment.BottomCenter: return TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter;
                case ContentAlignment.BottomRight: return TextFormatFlags.Bottom | TextFormatFlags.Right;
                default: return TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
            }
        }
    }
}
