using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>The header row of a collapsible card: title, a one-line summary, and a chevron.</summary>
    internal sealed class ExpanderRow : ThemedControl, IContentWidth
    {
        private const int RowHeight = 26;
        private const int TitleWidth = 78;
        private const int Gap = 8;
        private const int ChevronSize = 10;

        /// <summary>The widest summary: three color values (the main window shows "R · G · B").</summary>
        private const string WidestSummary = "255 · 255 · 255";

        private string _title = string.Empty;
        private string _summary = string.Empty;
        private bool _expanded;
        private int _titleColumn;

        /// <summary>Initializes a new instance of the <see cref="ExpanderRow"/> class.</summary>
        public ExpanderRow()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.OutlineButton;
            Cursor = Cursors.Hand;
        }

        /// <summary>
        /// Raised when the user expands or collapses the card.
        /// </summary>
        public event EventHandler? UserToggled;

        /// <summary>Gets or sets the title.</summary>
        public string Title
        {
            get => _title;
            set
            {
                _title = value ?? string.Empty;
                AccessibleName = _title;
                Invalidate();
            }
        }

        /// <summary>Gets or sets the summary shown next to the title.</summary>
        public string Summary
        {
            get => _summary;
            set
            {
                _summary = value ?? string.Empty;
                AccessibleDescription = _summary;
                Invalidate();
            }
        }

        /// <summary>Gets or sets a value indicating whether the card is expanded.</summary>
        public bool Expanded
        {
            get => _expanded;
            set
            {
                if (_expanded != value)
                {
                    _expanded = value;
                    Invalidate();
                    AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                }
            }
        }

        /// <summary>
        /// Gets or sets the width of the title column in pixels, shared with the slider label column of the same
        /// window (see <see cref="SliderRow.LabelColumnWidth"/>); never narrower than the default column.
        /// </summary>
        public int TitleColumnWidth
        {
            get => Math.Max(Px(TitleWidth), _titleColumn);
            set
            {
                int width = Math.Max(0, value);
                if (width != _titleColumn)
                {
                    _titleColumn = width;
                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Measures the width the title needs, in pixels.
        /// </summary>
        /// <returns>The width.</returns>
        public int MeasureTitle()
        {
            return MeasurePaddedLine(_title, Font);
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            return TitleColumnWidth + MeasurePaddedLine(WidestSummary, Font) + Px((Gap * 2) + ChevronSize);
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Toggle();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Toggle();
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            Color surface = Surface;
            const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            int titleColumn = TitleColumnWidth;
            TextRenderer.DrawText(g, _title, Font, new Rectangle(0, 0, titleColumn, Height), p.Text, surface, Flags);
            int summaryLeft = titleColumn + Px(Gap);
            int summaryWidth = Math.Max(0, Width - summaryLeft - Px(ChevronSize + Gap));
            TextRenderer.DrawText(g, _summary, Font, new Rectangle(summaryLeft, 0, summaryWidth, Height), p.SubtleText, surface, Flags);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float size = PxF(ChevronSize);
            var center = new PointF(Width - (size / 2f) - PxF(2f), Height / 2f);
            Drawing.DrawChevron(g, UiTheme.Pen(p.SubtleText, PxF(1.3f)), center, size * 0.6f, _expanded);
            DrawFocus(g, new RectangleF(PxF(1f), PxF(2f), Width - PxF(2f), Height - PxF(4f)), 4f);
        }

        private void Toggle()
        {
            Expanded = !Expanded;
            UserToggled?.Invoke(this, EventArgs.Empty);
        }
    }
}
