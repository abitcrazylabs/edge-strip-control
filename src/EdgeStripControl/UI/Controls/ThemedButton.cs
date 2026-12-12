using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>A rounded push button (height 22 logical pixels).</summary>
    internal sealed class ThemedButton : ThemedControl, IButtonControl
    {
        private const int ButtonHeight = 22;
        private const int HorizontalPadding = 10;
        private const int MinimumWidth = 64;

        private bool _hover;
        private bool _pressed;

        /// <summary>Initializes a new instance of the <see cref="ThemedButton"/> class.</summary>
        public ThemedButton()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        /// <summary>Gets or sets a value indicating whether this is the primary (accent) button.</summary>
        public bool IsPrimary { get; set; }

        /// <inheritdoc />
        public DialogResult DialogResult { get; set; }

        /// <inheritdoc />
        public void NotifyDefault(bool value)
        {
            Invalidate();
        }

        /// <inheritdoc />
        public void PerformClick()
        {
            if (Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = MeasureLine(Text, Font);
            return new Size(Math.Max(Px(MinimumWidth), text.Width + Px(HorizontalPadding * 2)), Px(ButtonHeight));
        }

        /// <inheritdoc />
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibleName = Text;
            Invalidate();

            // The preferred width follows the text, so the row it is in must place its children again.
            Parent?.PerformLayout(this, nameof(Text));
        }

        /// <inheritdoc />
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressed = e.Button == MouseButtons.Left;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                PerformClick();
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette;
            Color surface = Surface;
            Color back = IsPrimary ? p.SelectedBack : (_hover || _pressed ? p.Hover : p.CardBack);
            Color border = IsPrimary ? p.SelectedBack : p.Border;
            Color text = IsPrimary ? p.SelectedText : p.Text;
            if (!Enabled)
            {
                back = ThemePalette.Blend(back, surface, 0.4f);
                border = ThemePalette.Blend(border, surface, 0.4f);
                text = ThemePalette.Blend(text, back, 0.5f);
            }
            else if (IsPrimary && (_hover || _pressed))
            {
                back = ThemePalette.Blend(back, p.SelectedText, 0.88f);
            }

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = PxF(4f);
            Drawing.FillRounded(g, UiTheme.Brush(back), bounds, radius);
            Drawing.DrawRounded(g, UiTheme.Pen(border, 1f), bounds, radius);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, back, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            DrawFocus(g, RectangleF.Inflate(bounds, -PxF(1.5f), -PxF(1.5f)), 3f);
        }
    }
}
