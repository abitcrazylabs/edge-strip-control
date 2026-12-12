using System;
using System.Drawing;
using System.Windows.Forms;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// The button row at the bottom of a dialog: buttons right-aligned in the order they were added, 6 logical pixels
    /// apart, so the last (primary) button is on the far right.
    /// </summary>
    internal sealed class ButtonRow : ThemedControl, ISurface, IContentWidth
    {
        private const int RowHeight = 26;
        private const int Gap = 6;

        /// <summary>Initializes a new instance of the <see cref="ButtonRow"/> class.</summary>
        public ButtonRow()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        /// <inheritdoc />
        public Color SurfaceColor => Surface;

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            int total = 0;
            foreach (Control button in Controls)
            {
                total += button.GetPreferredSize(Size.Empty).Width;
            }

            return total + (Px(Gap) * Math.Max(0, Controls.Count - 1));
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            int x = Width;
            for (int i = Controls.Count - 1; i >= 0; i--)
            {
                Control button = Controls[i];
                Size size = button.GetPreferredSize(Size.Empty);
                x -= size.Width;
                button.SetBounds(Math.Max(0, x), (Height - size.Height) / 2, size.Width, size.Height);
                x -= Px(Gap);
            }
        }
    }
}
