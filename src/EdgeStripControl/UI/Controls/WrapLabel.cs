using System;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>Text color of a <see cref="WrapLabel"/>.</summary>
    internal enum TextTone
    {
        /// <summary>Main text color.</summary>
        Normal = 0,

        /// <summary>Secondary text color.</summary>
        Subtle = 1,

        /// <summary>Warning text color.</summary>
        Warning = 2,
    }

    /// <summary>Text that wraps to the available width; its height follows the text.</summary>
    internal sealed class WrapLabel : ThemedControl
    {
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        /// <summary>Initializes a new instance of the <see cref="WrapLabel"/> class.</summary>
        public WrapLabel()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        /// <summary>Gets or sets the text color.</summary>
        public TextTone Tone { get; set; }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = Math.Max(1, proposedSize.Width > 0 ? proposedSize.Width : Width);
            Size text = MeasureWrapped(Text, Font, width, Flags);
            return new Size(width, text.Height);
        }

        /// <inheritdoc />
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibleName = Text;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            ThemePalette p = Palette;
            Color color = Tone switch
            {
                TextTone.Subtle => p.SubtleText,
                TextTone.Warning => p.WarningText,
                _ => p.Text,
            };
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, color, Surface, Flags);
        }
    }
}
