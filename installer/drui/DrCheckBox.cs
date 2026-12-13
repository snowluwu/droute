using System;
using System.ComponentModel;
using System.Windows.Forms;
using System.Drawing;

namespace Droute.Ui
{
    [DefaultProperty(nameof(Checked))]
    [DefaultEvent(nameof(CheckedChanged))]
    [ToolboxItem(true)]
    public class DrCheckBox : CheckBox
    {
        public DrCheckBox()
        {
            Indicator = new DrChoiceAppearance(this);
            ForeColor = DrPalette.ColorOf(DrPalette.Text);
            BackColor = Color.Transparent;
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [Category("Checkbox Appearance")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public DrChoiceAppearance Indicator { get; }

        public override Size GetPreferredSize(Size proposedSize)
            => DrChoiceAppearance.GetPreferredSize(this, base.GetPreferredSize(proposedSize));

        protected override void OnPaint(PaintEventArgs e)
        {
            DrChoiceAppearance.PaintBackground(e.Graphics, this, e.ClipRectangle);
            Indicator.Draw(e.Graphics, this, CheckAlign, CheckState, false, Focused && ShowFocusCues, ShowKeyboardCues);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }
}
