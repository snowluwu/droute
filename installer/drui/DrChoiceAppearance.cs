using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Droute.Ui
{
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class DrChoiceAppearance
    {
        private readonly Control owner;
        private Color borderColor = DrPalette.ColorOf(DrPalette.Outline);
        private Color hoverColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color checkedColor = ColorTranslator.FromHtml("#4955D6");
        private Color markColor = Color.White;
        private Color focusColor = DrPalette.ColorOf(DrPalette.Accent);
        private Color disabledColor = ColorTranslator.FromHtml("#777C89");

        internal DrChoiceAppearance(Control owner) => this.owner = owner;

        [DefaultValue(typeof(Color), DrPalette.Outline)]
        public Color BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color HoverColor { get => hoverColor; set => SetColor(ref hoverColor, value); }

        [DefaultValue(typeof(Color), "#4955D6")]
        public Color CheckedColor { get => checkedColor; set => SetColor(ref checkedColor, value); }

        [DefaultValue(typeof(Color), "White")]
        public Color MarkColor { get => markColor; set => SetColor(ref markColor, value); }

        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        [DefaultValue(typeof(Color), "#777C89")]
        public Color DisabledColor { get => disabledColor; set => SetColor(ref disabledColor, value); }

        public override string ToString() => "Indicator colors";

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            owner.Invalidate();
        }

        internal static void PaintBackground(Graphics graphics, Control control, Rectangle bounds)
        {
            // Draw only the local surface. WinForms transparent background painting would
            // replay the parent's custom paint with a translated graphics context.
            Color color = control.BackColor;
            for (Control parent = control.Parent; color.A != 255 && parent != null; parent = parent.Parent)
                color = parent is DrGroupBox group ? group.PanelColor : parent.BackColor;

            using (var fill = new SolidBrush(color.A == 255 ? color : DrPalette.ColorOf(DrPalette.Content)))
                graphics.FillRectangle(fill, bounds);
        }

        internal static Size GetPreferredSize(ButtonBase control, Size nativeSize)
        {
            int glyph = Scale(control, 18);
            var label = TextRenderer.MeasureText(control.Text, control.Font, Size.Empty,
                TextFormatFlags.SingleLine);
            return new Size(Math.Max(nativeSize.Width, glyph + Scale(control, 8) + label.Width + control.Padding.Horizontal),
                Math.Max(nativeSize.Height, Math.Max(glyph, label.Height) + Scale(control, 4) + control.Padding.Vertical));
        }

        internal void Draw(Graphics graphics, ButtonBase control, ContentAlignment checkAlign,
            CheckState state, bool radio, bool showFocus, bool showMnemonic)
        {
            var bounds = control.ClientRectangle;
            var content = Rectangle.FromLTRB(bounds.Left + control.Padding.Left, bounds.Top + control.Padding.Top,
                bounds.Right - control.Padding.Right, bounds.Bottom - control.Padding.Bottom);
            if (content.Width <= 0 || content.Height <= 0)
                return;

            bool rtl = control.RightToLeft == RightToLeft.Yes;
            TextFormatFlags glyphAlignment = AlignmentFlags(checkAlign, rtl);
            int size = Math.Min(Scale(control, 18), Math.Min(content.Width, content.Height));
            bool atRight = (glyphAlignment & TextFormatFlags.Right) != 0;
            bool atCenter = (glyphAlignment & TextFormatFlags.HorizontalCenter) != 0;
            int x = atRight ? content.Right - size : atCenter ? content.Left + (content.Width - size) / 2 : content.Left;
            int y = (glyphAlignment & TextFormatFlags.Bottom) != 0 ? content.Bottom - size
                : (glyphAlignment & TextFormatFlags.VerticalCenter) != 0 ? content.Top + (content.Height - size) / 2
                : content.Top;
            var indicator = new Rectangle(x, y, size, size);

            bool hovered = control.IsHandleCreated && bounds.Contains(control.PointToClient(Control.MousePosition));
            Color outline = !control.Enabled ? DisabledColor : showFocus ? FocusColor : hovered ? HoverColor : BorderColor;
            Color fill = control.Enabled ? CheckedColor : DrPalette.ColorOf(DrPalette.Content);
            Color mark = control.Enabled ? MarkColor : DisabledColor;
            DrawIndicator(graphics, indicator, outline, fill, mark, state, radio, Scale(control, 1));

            if (string.IsNullOrEmpty(control.Text))
                return;

            int gap = Scale(control, 8);
            var textBounds = content;
            if (atRight)
                textBounds.Width = indicator.Left - gap - textBounds.Left;
            else if (atCenter && y == content.Top && content.Height >= size * 2 + gap)
                textBounds = Rectangle.FromLTRB(content.Left, indicator.Bottom + gap, content.Right, content.Bottom);
            else if (atCenter && y == content.Bottom - size && content.Height >= size * 2 + gap)
                textBounds.Height = indicator.Top - gap - content.Top;
            else
                textBounds = Rectangle.FromLTRB(indicator.Right + gap, content.Top, content.Right, content.Bottom);

            if (textBounds.Width <= 0 || textBounds.Height <= 0)
                return;

            var flags = AlignmentFlags(control.TextAlign, rtl) | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;
            if (!control.UseMnemonic)
                flags |= TextFormatFlags.NoPrefix;
            else if (!showMnemonic)
                flags |= TextFormatFlags.HidePrefix;
            if (rtl)
                flags |= TextFormatFlags.RightToLeft;

            TextRenderer.DrawText(graphics, control.Text, control.Font, textBounds,
                control.Enabled ? control.ForeColor : DrPalette.ColorOf(DrPalette.MutedText), flags);
        }

        private static void DrawIndicator(Graphics graphics, Rectangle bounds, Color outline, Color fill,
            Color mark, CheckState state, bool radio, int stroke)
        {
            if (bounds.Width < stroke * 2)
                return;

            var shape = (RectangleF)bounds;
            shape.Inflate(-stroke / 2f, -stroke / 2f);
            var graphicsState = graphics.Save();
            try
            {
                if (radio)
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (var pen = new Pen(outline, stroke))
                using (var fillBrush = new SolidBrush(fill))
                using (var markBrush = new SolidBrush(mark))
                {
                    if (radio)
                    {
                        if (state == CheckState.Checked)
                        {
                            graphics.FillEllipse(fillBrush, shape);
                            var dot = shape;
                            dot.Inflate(-shape.Width * .28f, -shape.Height * .28f);
                            graphics.FillEllipse(markBrush, dot);
                        }
                        graphics.DrawEllipse(pen, shape);
                    }
                    else
                    {
                        if (state != CheckState.Unchecked)
                            graphics.FillRectangle(fillBrush, shape);
                        graphics.DrawRectangle(pen, shape.X, shape.Y, shape.Width, shape.Height);

                        float x = bounds.Left;
                        float y = bounds.Top;
                        float size = bounds.Width;
                        if (state == CheckState.Indeterminate)
                            graphics.FillRectangle(markBrush, x + size * .24f, y + size * .44f, size * .52f, stroke * 2);
                        else if (state == CheckState.Checked)
                        {
                            graphics.SmoothingMode = SmoothingMode.AntiAlias;
                            using (var checkPen = new Pen(mark, stroke * 2))
                                graphics.DrawLines(checkPen, new[]
                                {
                                    new PointF(x + size * .24f, y + size * .50f),
                                    new PointF(x + size * .43f, y + size * .68f),
                                    new PointF(x + size * .76f, y + size * .33f)
                                });
                        }
                    }
                }
            }
            finally
            {
                graphics.Restore(graphicsState);
            }
        }

        private static TextFormatFlags AlignmentFlags(ContentAlignment alignment, bool rtl)
        {
            TextFormatFlags horizontal;
            switch (alignment)
            {
                case ContentAlignment.TopCenter:
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.BottomCenter:
                    horizontal = TextFormatFlags.HorizontalCenter;
                    break;
                case ContentAlignment.TopRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.BottomRight:
                    horizontal = rtl ? TextFormatFlags.Left : TextFormatFlags.Right;
                    break;
                default:
                    horizontal = rtl ? TextFormatFlags.Right : TextFormatFlags.Left;
                    break;
            }

            switch (alignment)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.TopCenter:
                case ContentAlignment.TopRight:
                    return horizontal | TextFormatFlags.Top;
                case ContentAlignment.BottomLeft:
                case ContentAlignment.BottomCenter:
                case ContentAlignment.BottomRight:
                    return horizontal | TextFormatFlags.Bottom;
                default:
                    return horizontal | TextFormatFlags.VerticalCenter;
            }
        }

        private static int Scale(Control control, int pixels) => Math.Max(1, (pixels * control.DeviceDpi + 48) / 96);
    }
}
