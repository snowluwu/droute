using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Droute.Ui
{
    [DefaultProperty(nameof(Value))]
    [DefaultEvent(nameof(ValueChanged))]
    [ToolboxItem(true)]
    public class DrNumericUpDown : UserControl, ISupportInitialize
    {
        private readonly NumericUpDown editor;
        private decimal? initialValue;
        private Color borderColor = DrPalette.ColorOf(DrPalette.Outline);
        private Color hoverBorderColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color focusColor = DrPalette.ColorOf(DrPalette.Accent);
        private Color disabledBackColor = DrPalette.ColorOf(DrPalette.Content);
        private Color disabledBorderColor = DrPalette.ColorOf("#535764");
        private Color arrowColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color arrowHoverColor = DrPalette.ColorOf(DrPalette.Text);
        private Color arrowPressedColor = DrPalette.ColorOf(DrPalette.Accent);

        public DrNumericUpDown()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = DrPalette.ColorOf(DrPalette.Card);
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
            Padding = DefaultPadding;

            editor = new NumericUpDown { BorderStyle = BorderStyle.None };
            editor.ValueChanged += (sender, e) => OnValueChanged(e);
            editor.Enter += (sender, e) => Invalidate();
            editor.Leave += (sender, e) => Invalidate();
            editor.KeyDown += (sender, e) => OnKeyDown(e);
            editor.KeyPress += (sender, e) => OnKeyPress(e);
            editor.KeyUp += (sender, e) => OnKeyUp(e);
            foreach (Control child in editor.Controls)
            {
                child.MouseEnter += (sender, e) => Invalidate();
                child.MouseLeave += (sender, e) => Invalidate();
                if (!(child is TextBoxBase))
                    child.Paint += PaintArrows;
            }

            Controls.Add(editor);
            UpdateEditorColors();
        }

        protected override Size DefaultSize => new Size(140, 36);
        protected override Padding DefaultPadding => new Padding(10, 4, 8, 4);

        [Category("Numeric")]
        [DefaultValue(typeof(decimal), "0")]
        [RefreshProperties(RefreshProperties.All)]
        public decimal Minimum { get => editor.Minimum; set => editor.Minimum = value; }

        [Category("Numeric")]
        [DefaultValue(typeof(decimal), "100")]
        [RefreshProperties(RefreshProperties.All)]
        public decimal Maximum { get => editor.Maximum; set => editor.Maximum = value; }

        [Category("Numeric")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal Value
        {
            get => initialValue ?? editor.Value;
            set
            {
                if (initialValue.HasValue)
                    initialValue = value;
                else
                    editor.Value = value;
            }
        }

        [Category("Numeric")]
        [DefaultValue(typeof(decimal), "1")]
        public decimal Increment { get => editor.Increment; set => editor.Increment = value; }

        [Category("Numeric")]
        [DefaultValue(0)]
        public int DecimalPlaces { get => editor.DecimalPlaces; set => editor.DecimalPlaces = value; }

        [Category("Numeric")]
        [DefaultValue(false)]
        public bool ThousandsSeparator { get => editor.ThousandsSeparator; set => editor.ThousandsSeparator = value; }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => editor.ReadOnly; set => editor.ReadOnly = value; }

        [Category("Appearance")]
        [DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TextAlign { get => editor.TextAlign; set => editor.TextAlign = value; }

        [Category("Numeric Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Outline)]
        public Color BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        [Category("Numeric Appearance")]
        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color ArrowColor { get => arrowColor; set => SetColor(ref arrowColor, value); }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color HoverBorderColor { get => hoverBorderColor; set => SetColor(ref hoverBorderColor, value); }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), DrPalette.Content)]
        public Color DisabledBackColor { get => disabledBackColor; set { disabledBackColor = value; UpdateEditorColors(); } }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), "#535764")]
        public Color DisabledBorderColor { get => disabledBorderColor; set => SetColor(ref disabledBorderColor, value); }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), DrPalette.Text)]
        public Color ArrowHoverColor { get => arrowHoverColor; set => SetColor(ref arrowHoverColor, value); }

        [Category("Numeric States")]
        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color ArrowPressedColor { get => arrowPressedColor; set => SetColor(ref arrowPressedColor, value); }

        [Category("Action")]
        public event EventHandler ValueChanged;

        protected virtual void OnValueChanged(EventArgs e)
        {
            if (!initialValue.HasValue)
                ValueChanged?.Invoke(this, e);
        }

        // The designer can assign Value before it sets the final range.
        public void BeginInit() => initialValue = editor.Value;

        public void EndInit()
        {
            if (!initialValue.HasValue)
                return;

            decimal value = Math.Max(Minimum, Math.Min(Maximum, initialValue.Value));
            initialValue = null;
            editor.Value = value;
        }

        public void SelectAll() => editor.Select(0, editor.Text.Length);
        public void UpButton() => editor.UpButton();
        public void DownButton() => editor.DownButton();

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (editor == null)
                return;

            var area = DisplayRectangle;
            int height = editor.PreferredHeight;
            editor.SetBounds(area.X, area.Y + Math.Max(0, (area.Height - height) / 2), area.Width, height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var brush = new SolidBrush(Enabled ? BackColor : DisabledBackColor))
                e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 2 || Height < 2)
                return;

            bool hovered = ClientRectangle.Contains(PointToClient(MousePosition));
            Color color = !Enabled ? DisabledBorderColor : ContainsFocus ? FocusColor
                : hovered ? HoverBorderColor : BorderColor;
            using (var pen = new Pen(color))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private void PaintArrows(object sender, PaintEventArgs e)
        {
            var buttons = (Control)sender;
            var mouse = buttons.PointToClient(MousePosition);
            bool hovered = buttons.ClientRectangle.Contains(mouse);
            float half = buttons.Height / 2f;
            float x = buttons.Width / 2f;
            float radius = Math.Min(x / 2, half * 0.4f);
            e.Graphics.Clear(editor.BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < 2; i++)
            {
                bool active = hovered && (mouse.Y < half) == (i == 0);
                Color color = !Enabled ? DisabledBorderColor : !active ? ArrowColor
                    : buttons.Capture ? ArrowPressedColor : ArrowHoverColor;
                float y = half * (i + 0.5f);
                float offset = i == 0 ? radius / 2 : -radius / 2;
                using (var pen = new Pen(color, Math.Max(1f, DeviceDpi / 72f)))
                    e.Graphics.DrawLines(pen, new[] { new PointF(x - radius, y + offset),
                        new PointF(x, y - offset), new PointF(x + radius, y + offset) });
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                editor.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PerformLayout(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); UpdateEditorColors(); }
        protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); UpdateEditorColors(); }
        protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); UpdateEditorColors(); }

        private void UpdateEditorColors()
        {
            if (editor == null)
                return;
            editor.BackColor = Enabled ? BackColor : DisabledBackColor;
            editor.ForeColor = ForeColor;
            Invalidate(true);
        }

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            Invalidate(true);
        }
    }
}
