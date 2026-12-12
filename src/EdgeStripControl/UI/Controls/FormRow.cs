using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// One row (26 logical pixels high) that lays out its children left to right, vertically centered, 8 logical
    /// pixels apart.
    /// </summary>
    internal sealed class FormRow : ThemedControl, ISurface, IContentWidth
    {
        private const int RowHeight = 26;
        private const int Gap = 8;

        private readonly Dictionary<Control, int> _widths = new Dictionary<Control, int>();
        private readonly HashSet<Control> _hidden = new HashSet<Control>();

        /// <summary>Initializes a new instance of the <see cref="FormRow"/> class.</summary>
        public FormRow()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        /// <summary>Gets or sets the child that takes the remaining width, if any.</summary>
        public Control? FillControl { get; set; }

        /// <inheritdoc />
        public Color SurfaceColor => Surface;

        /// <summary>
        /// Adds a child at the end of the row.
        /// </summary>
        /// <param name="child">The child.</param>
        /// <param name="logicalWidth">A minimum width in logical units, or 0 for the child's preferred width.</param>
        /// <param name="fill">Whether this child takes the remaining width.</param>
        public void Add(Control child, int logicalWidth = 0, bool fill = false)
        {
            if (child is null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            _widths[child] = Math.Max(0, logicalWidth);
            Controls.Add(child);
            if (fill)
            {
                FillControl = child;
            }
        }

        /// <summary>Shows or hides a child; hidden children take no space.</summary>
        /// <param name="child">The child.</param>
        /// <param name="shown">Whether the child is shown.</param>
        public void SetShown(Control child, bool shown)
        {
            if (child is null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            bool changed = shown ? _hidden.Remove(child) : _hidden.Add(child);
            child.Visible = shown;
            if (changed)
            {
                PerformLayout();
            }
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            int total = 0;
            int shown = 0;
            foreach (Control child in Controls)
            {
                if (_hidden.Contains(child))
                {
                    continue;
                }

                // The fill child needs only its own content width (a label: its text); one without it (for
                // example a text field) takes whatever width is left.
                total += ReferenceEquals(child, FillControl)
                    ? (child as IContentWidth)?.MinimumContentWidth() ?? 0
                    : WidthOf(child);
                shown++;
            }

            return total + (Px(Gap) * Math.Max(0, shown - 1));
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            int gap = Px(Gap);
            var widths = new int[Controls.Count];
            int used = 0;
            int shown = 0;
            for (int i = 0; i < Controls.Count; i++)
            {
                Control child = Controls[i];
                if (_hidden.Contains(child) || ReferenceEquals(child, FillControl))
                {
                    continue;
                }

                widths[i] = WidthOf(child);
                used += widths[i];
                shown++;
            }

            bool hasFill = FillControl is not null && !_hidden.Contains(FillControl);
            if (hasFill)
            {
                shown++;
            }

            used += gap * Math.Max(0, shown - 1);
            int x = 0;
            for (int i = 0; i < Controls.Count; i++)
            {
                Control child = Controls[i];
                if (_hidden.Contains(child))
                {
                    continue;
                }

                int width = ReferenceEquals(child, FillControl) ? Math.Max(0, Width - used) : widths[i];
                int height = Math.Min(Height, child.GetPreferredSize(new Size(width, 0)).Height);
                child.SetBounds(x, (Height - height) / 2, width, height);
                x += width + gap;
            }
        }

        private int WidthOf(Control child)
        {
            // A width given in Add is a minimum: a child that reports its content width (texts, choices)
            // gets more room when a language or text size needs it.
            int content = (child as IContentWidth)?.MinimumContentWidth() ?? 0;
            return _widths.TryGetValue(child, out int logical) && logical > 0
                ? Math.Max(Px(logical), content)
                : Math.Max(child.GetPreferredSize(Size.Empty).Width, content);
        }
    }
}
