using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>Lays out its children top to bottom at full width, each at its preferred height.</summary>
    internal class StackPanel : Panel, ISurface, IContentWidth
    {
        private readonly HashSet<Control> _hidden = new HashSet<Control>();

        /// <summary>Initializes a new instance of the <see cref="StackPanel"/> class.</summary>
        public StackPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        /// <summary>Gets or sets the inner padding (left, top, right, bottom) in logical units.</summary>
        public Padding LogicalPadding { get; set; }

        /// <summary>Gets or sets the vertical space between children, in logical units.</summary>
        public int Spacing { get; set; }

        /// <inheritdoc />
        public virtual Color SurfaceColor => (Parent as ISurface)?.SurfaceColor ?? UiTheme.Current.WindowBack;

        /// <summary>Shows or hides a child.</summary>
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
                Parent?.PerformLayout();
            }
        }

        /// <summary>Returns whether a child is shown (see <see cref="SetShown"/>).</summary>
        /// <param name="child">The child.</param>
        /// <returns><see langword="true"/> if shown.</returns>
        public bool IsShown(Control child)
        {
            return !_hidden.Contains(child);
        }

        /// <summary>
        /// Returns the smallest width at which every child that reports one fits, plus the padding.
        /// </summary>
        /// <returns>The width in pixels, or 0 if no child reports one.</returns>
        public int MinimumContentWidth()
        {
            int widest = 0;
            foreach (Control child in Controls)
            {
                if (child is IContentWidth content)
                {
                    widest = Math.Max(widest, content.MinimumContentWidth());
                }
            }

            return widest == 0 ? 0 : widest + ScaledPadding().Horizontal;
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : Width;
            Padding pad = ScaledPadding();
            int inner = Math.Max(0, width - pad.Horizontal);
            int height = pad.Vertical;
            int count = 0;
            foreach (Control child in Controls)
            {
                if (_hidden.Contains(child))
                {
                    continue;
                }

                height += child.GetPreferredSize(new Size(inner, 0)).Height;
                count++;
            }

            if (count > 1)
            {
                height += LogicalToDeviceUnits(UiFonts.ScaleLogical(Spacing)) * (count - 1);
            }

            return new Size(width, height);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            Padding pad = ScaledPadding();
            int inner = Math.Max(0, Width - pad.Horizontal);
            int y = pad.Top;
            int spacing = LogicalToDeviceUnits(UiFonts.ScaleLogical(Spacing));
            foreach (Control child in Controls)
            {
                if (_hidden.Contains(child))
                {
                    continue;
                }

                int height = child.GetPreferredSize(new Size(inner, 0)).Height;
                child.SetBounds(pad.Left, y, inner, height);
                y += height + spacing;
            }
        }

        /// <inheritdoc />
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear((Parent as ISurface)?.SurfaceColor ?? UiTheme.Current.WindowBack);
        }

        private Padding ScaledPadding()
        {
            Padding p = LogicalPadding;
            return new Padding(
                LogicalToDeviceUnits(UiFonts.ScaleLogical(p.Left)),
                LogicalToDeviceUnits(UiFonts.ScaleLogical(p.Top)),
                LogicalToDeviceUnits(UiFonts.ScaleLogical(p.Right)),
                LogicalToDeviceUnits(UiFonts.ScaleLogical(p.Bottom)));
        }
    }

    /// <summary>
    /// A rounded card with a border; its children are drawn on the card color.
    /// </summary>
    internal sealed class CardPanel : StackPanel
    {
        /// <summary>Initializes a new instance of the <see cref="CardPanel"/> class.</summary>
        public CardPanel()
        {
            LogicalPadding = new Padding(10, 5, 10, 5);
        }

        /// <inheritdoc />
        public override Color SurfaceColor => UiTheme.Current.CardBack;

        /// <inheritdoc />
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = 6f * DeviceDpi / 96f;
            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Drawing.FillRounded(g, UiTheme.Brush(UiTheme.Current.CardBack), bounds, radius);
            Drawing.DrawRounded(g, UiTheme.Pen(UiTheme.Current.Border, 1f), bounds, radius);
        }
    }
}
