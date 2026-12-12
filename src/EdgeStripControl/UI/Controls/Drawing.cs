using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// Shape helpers for the custom-drawn controls.
    /// </summary>
    internal static class Drawing
    {
        /// <summary>Creates a rounded rectangle path.</summary>
        /// <param name="bounds">The rectangle.</param>
        /// <param name="radius">The corner radius in pixels.</param>
        /// <returns>The path.</returns>
        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
            if (r <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            float d = r * 2f;
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Fills a rounded rectangle.
        /// </summary>
        /// <param name="g">The graphics.</param>
        /// <param name="brush">The brush.</param>
        /// <param name="bounds">The rectangle.</param>
        /// <param name="radius">The corner radius in pixels.</param>
        public static void FillRounded(Graphics g, Brush brush, RectangleF bounds, float radius)
        {
            using (GraphicsPath path = RoundedRectangle(bounds, radius))
            {
                g.FillPath(brush, path);
            }
        }

        /// <summary>
        /// Draws a rounded rectangle outline.
        /// </summary>
        /// <param name="g">The graphics.</param>
        /// <param name="pen">The pen.</param>
        /// <param name="bounds">The rectangle.</param>
        /// <param name="radius">The corner radius in pixels.</param>
        public static void DrawRounded(Graphics g, Pen pen, RectangleF bounds, float radius)
        {
            using (GraphicsPath path = RoundedRectangle(bounds, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        /// <summary>
        /// Draws a small chevron (down, or up when <paramref name="up"/> is set) centered at a point.
        /// </summary>
        /// <param name="g">The graphics.</param>
        /// <param name="pen">The pen.</param>
        /// <param name="center">The center point.</param>
        /// <param name="size">The chevron width in pixels.</param>
        /// <param name="up">Whether the chevron points up.</param>
        public static void DrawChevron(Graphics g, Pen pen, PointF center, float size, bool up)
        {
            float half = size / 2f;
            float rise = size / 4f;
            float y1 = up ? center.Y + rise : center.Y - rise;
            float y2 = up ? center.Y - rise : center.Y + rise;
            g.DrawLines(pen, new[]
            {
                new PointF(center.X - half, y1),
                new PointF(center.X, y2),
                new PointF(center.X + half, y1),
            });
        }
    }
}
