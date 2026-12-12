using System;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>A single line of text in the main or secondary text color (26 logical pixels high).</summary>
    internal sealed class TextLabel : ThemedControl, IContentWidth
    {
        private const int RowHeight = 26;
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        /// <summary>Initializes a new instance of the <see cref="TextLabel"/> class.</summary>
        public TextLabel()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        /// <summary>Gets or sets a value indicating whether the text uses the secondary text color.</summary>
        public bool Subtle { get; set; }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            return MeasureLine(Text, Font).Width;
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(MeasureLine(Text, Font).Width, Px(RowHeight));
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
        protected override void OnPaint(PaintEventArgs e)
        {
            ThemePalette p = Palette;
            Color color = Subtle ? p.SubtleText : p.Text;
            if (!Enabled)
            {
                color = ThemePalette.Blend(color, Surface, 0.5f);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, color, Surface, Flags);
        }
    }
}
