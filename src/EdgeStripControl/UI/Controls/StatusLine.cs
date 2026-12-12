using System;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// The bottom line of the main window: the result of the last operation, and the Apply button
    /// in manual apply mode.
    /// </summary>
    internal sealed class StatusLine : ThemedControl, ISurface
    {
        private const int RowHeight = 26;
        private const int Gap = 8;

        private string _message = string.Empty;
        private bool _isWarning;

        /// <summary>Initializes a new instance of the <see cref="StatusLine"/> class.</summary>
        public StatusLine()
        {
            ApplyButton = new ThemedButton { IsPrimary = true, Visible = false };
            Controls.Add(ApplyButton);
        }

        /// <summary>Gets the Apply button.</summary>
        public ThemedButton ApplyButton { get; }

        /// <inheritdoc />
        public Color SurfaceColor => Surface;

        /// <summary>
        /// Sets the message.
        /// </summary>
        /// <param name="message">The text.</param>
        /// <param name="isWarning">Whether to show it in the warning color.</param>
        public void SetMessage(string message, bool isWarning)
        {
            _message = message ?? string.Empty;
            _isWarning = isWarning;
            AccessibleName = _message;
            Invalidate();
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            Size size = ApplyButton.GetPreferredSize(Size.Empty);
            ApplyButton.SetBounds(Width - size.Width, (Height - size.Height) / 2, size.Width, size.Height);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            ThemePalette p = Palette;
            int right = ApplyButton.Visible ? ApplyButton.Left - Px(Gap) : Width;
            TextRenderer.DrawText(
                e.Graphics,
                _message,
                Font,
                new Rectangle(0, 0, Math.Max(0, right), Height),
                _isWarning ? p.WarningText : p.SubtleText,
                Surface,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
