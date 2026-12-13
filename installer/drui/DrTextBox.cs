using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Droute.Ui
{
    [DefaultProperty(nameof(Text))]
    [DefaultEvent(nameof(TextChanged))]
    [ToolboxItem(true)]
    public class DrTextBox : UserControl
    {
        private const int EmSetCueBanner = 0x1501;

        private readonly TextBox editor;
        private Color borderColor = DrPalette.ColorOf(DrPalette.Outline);
        private Color hoverBorderColor = DrPalette.ColorOf(DrPalette.MutedText);
        private Color focusColor = DrPalette.ColorOf(DrPalette.Accent);
        private Color disabledBackColor = DrPalette.ColorOf(DrPalette.Content);
        private Color disabledBorderColor = ColorTranslator.FromHtml("#535764");
        private string placeholderText = string.Empty;

        public DrTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = DrPalette.ColorOf(DrPalette.Card);
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
            Padding = DefaultPadding;

            editor = new TextBox
            {
                AutoSize = true,
                BorderStyle = BorderStyle.None,
                AccessibleRole = AccessibleRole.Text
            };
            editor.HandleCreated += (sender, args) => UpdatePlaceholder();
            editor.TextChanged += (sender, args) => OnTextChanged(args);
            editor.KeyDown += (sender, args) => OnKeyDown(args);
            editor.KeyPress += (sender, args) => OnKeyPress(args);
            editor.KeyUp += (sender, args) => OnKeyUp(args);
            editor.GotFocus += (sender, args) => Invalidate();
            editor.LostFocus += (sender, args) => Invalidate();
            editor.MouseEnter += (sender, args) => Invalidate();
            editor.MouseLeave += (sender, args) => Invalidate();

            Controls.Add(editor);
            UpdateEditorColors();
        }

        protected override Size DefaultSize => new Size(200, 36);
        protected override Padding DefaultPadding => new Padding(10, 4, 10, 4);

        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Category("Appearance")]
        [DefaultValue("")]
        [Localizable(true)]
        public override string Text
        {
            get => editor?.Text ?? base.Text;
            set
            {
                if (editor == null)
                    base.Text = value;
                else
                    editor.Text = value;
            }
        }

        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [Category("Property Changed")]
        public new event EventHandler TextChanged
        {
            add => base.TextChanged += value;
            remove => base.TextChanged -= value;
        }

        [Category("Appearance")]
        [DefaultValue("")]
        [Localizable(true)]
        [Description("Hint displayed while the single-line field is empty.")]
        public string PlaceholderText
        {
            get => placeholderText;
            set
            {
                placeholderText = value ?? string.Empty;
                UpdatePlaceholder();
            }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get => editor.ReadOnly;
            set => editor.ReadOnly = value;
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool Multiline
        {
            get => editor.Multiline;
            set
            {
                if (editor.Multiline == value)
                    return;
                editor.Multiline = value;
                PerformLayout();
                UpdatePlaceholder();
            }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool UseSystemPasswordChar
        {
            get => editor.UseSystemPasswordChar;
            set => editor.UseSystemPasswordChar = value;
        }

        [Category("Behavior")]
        [DefaultValue(32767)]
        public int MaxLength
        {
            get => editor.MaxLength;
            set => editor.MaxLength = value;
        }

        [Category("Appearance")]
        [DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TextAlign
        {
            get => editor.TextAlign;
            set => editor.TextAlign = value;
        }

        [Category("Text box Appearance")]
        [DefaultValue(typeof(Color), DrPalette.Outline)]
        public Color BorderColor { get => borderColor; set => SetColor(ref borderColor, value); }

        [Category("Text box States")]
        [DefaultValue(typeof(Color), DrPalette.MutedText)]
        public Color HoverBorderColor { get => hoverBorderColor; set => SetColor(ref hoverBorderColor, value); }

        [Category("Text box States")]
        [DefaultValue(typeof(Color), DrPalette.Accent)]
        public Color FocusColor { get => focusColor; set => SetColor(ref focusColor, value); }

        [Category("Text box States")]
        [DefaultValue(typeof(Color), DrPalette.Content)]
        public Color DisabledBackColor
        {
            get => disabledBackColor;
            set
            {
                disabledBackColor = value;
                UpdateEditorColors();
            }
        }

        [Category("Text box States")]
        [DefaultValue(typeof(Color), "#535764")]
        public Color DisabledBorderColor { get => disabledBorderColor; set => SetColor(ref disabledBorderColor, value); }

        public void SelectAll() => editor.SelectAll();

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (editor == null)
                return;

            var area = DisplayRectangle;
            int border = Math.Max(1, LogicalToDeviceUnits(1));
            area.Inflate(-border, -border);
            int height = editor.Multiline ? Math.Max(0, area.Height) : editor.PreferredHeight;
            editor.SetBounds(area.X, area.Y + Math.Max(0, (area.Height - height) / 2),
                Math.Max(0, area.Width), height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var fill = new SolidBrush(Enabled ? BackColor : DisabledBackColor))
                e.Graphics.FillRectangle(fill, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 2 || Height < 2)
                return;

            bool hovered = IsHandleCreated && ClientRectangle.Contains(PointToClient(MousePosition));
            Color color = !Enabled ? DisabledBorderColor : ContainsFocus ? FocusColor
                : hovered ? HoverBorderColor : BorderColor;
            if (color.A != 0)
            {
                using (var pen = new Pen(color))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && editor.CanFocus)
                editor.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
        protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); UpdateEditorColors(); }
        protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); UpdateEditorColors(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); UpdateEditorColors(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PerformLayout(); }

        private void UpdateEditorColors()
        {
            if (editor == null)
                return;
            editor.BackColor = Enabled ? BackColor : DisabledBackColor;
            editor.ForeColor = ForeColor;
            Invalidate();
        }

        private void UpdatePlaceholder()
        {
            if (editor.IsHandleCreated && !editor.Multiline)
                SendMessage(editor.Handle, EmSetCueBanner, IntPtr.Zero, placeholderText);
        }

        private void SetColor(ref Color field, Color value)
        {
            field = value;
            Invalidate();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, string lParam);
    }
}
