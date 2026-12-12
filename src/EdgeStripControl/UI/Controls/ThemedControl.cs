using System;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// A container that tells its children which color they are drawn on.
    /// </summary>
    internal interface ISurface
    {
        /// <summary>Gets the background color of the container.</summary>
        Color SurfaceColor { get; }
    }

    /// <summary>
    /// Base class of the custom-drawn controls: double-buffered, painted on the parent's surface color, sized in
    /// logical (96 DPI) units for 9-point text, scaled to the chosen text size (<see cref="UiFonts.ScaleLogical"/>)
    /// and to the current monitor.
    /// </summary>
    internal abstract class ThemedControl : Control
    {
        /// <summary>Initializes a new instance of the <see cref="ThemedControl"/> class.</summary>
        protected ThemedControl()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }

        /// <summary>Extra width, in logical units, added to measured single-line text.</summary>
        protected const int TextSlack = 3;

        /// <summary>Flags for measuring one line of text.</summary>
        protected const TextFormatFlags MeasureLineFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        /// <summary>Gets the current palette.</summary>
        protected static ThemePalette Palette => UiTheme.Current;

        /// <summary>Gets the color this control is drawn on.</summary>
        protected Color Surface => (Parent as ISurface)?.SurfaceColor ?? Palette.WindowBack;

        /// <summary>
        /// Converts a length in logical (96 DPI) units to pixels on the current monitor.
        /// </summary>
        /// <param name="logical">The logical length.</param>
        /// <returns>The length in pixels.</returns>
        protected int Px(int logical)
        {
            return LogicalToDeviceUnits(UiFonts.ScaleLogical(logical));
        }

        /// <summary>
        /// Converts a length in logical (96 DPI) units to pixels on the current monitor.
        /// </summary>
        /// <param name="logical">The logical length.</param>
        /// <returns>The length in pixels.</returns>
        protected float PxF(float logical)
        {
            return logical * UiFonts.Scale * DeviceDpi / 96f;
        }

        /// <summary>
        /// Measures one line of text the way it is drawn (on this control's device context), plus
        /// <see cref="TextSlack"/>.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="font">The font.</param>
        /// <returns>The size in pixels.</returns>
        protected Size MeasureLine(string? text, Font font)
        {
            using (Graphics g = CreateGraphics())
            {
                Size size = TextRenderer.MeasureText(g, text ?? string.Empty, font, Size.Empty, MeasureLineFlags);
                return new Size(size.Width + Px(TextSlack), size.Height);
            }
        }

        /// <summary>
        /// Measures one line of text drawn without <see cref="TextFormatFlags.NoPadding"/> (TextRenderer then adds a
        /// small margin on both sides), plus <see cref="TextSlack"/>.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="font">The font.</param>
        /// <returns>The width in pixels.</returns>
        protected int MeasurePaddedLine(string? text, Font font)
        {
            using (Graphics g = CreateGraphics())
            {
                Size size = TextRenderer.MeasureText(g, text ?? string.Empty, font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                return size.Width + Px(TextSlack);
            }
        }

        /// <summary>Measures wrapped text the way it is drawn (on this control's device context).</summary>
        /// <param name="text">The text.</param>
        /// <param name="font">The font.</param>
        /// <param name="width">The width it is drawn in, in pixels.</param>
        /// <param name="flags">The flags used for drawing (must include <see cref="TextFormatFlags.WordBreak"/>).</param>
        /// <returns>The size in pixels.</returns>
        protected Size MeasureWrapped(string? text, Font font, int width, TextFormatFlags flags)
        {
            using (Graphics g = CreateGraphics())
            {
                int measureWidth = Math.Max(1, width - Px(TextSlack));
                return TextRenderer.MeasureText(g, text ?? string.Empty, font, new Size(measureWidth, int.MaxValue), flags);
            }
        }

        /// <summary>
        /// Draws the keyboard focus cue: a rounded outline in the accent color.
        /// </summary>
        /// <param name="g">The graphics.</param>
        /// <param name="bounds">The area to outline.</param>
        /// <param name="radius">The corner radius in logical units.</param>
        protected void DrawFocus(Graphics g, RectangleF bounds, float radius)
        {
            if (Focused && ShowFocusCues)
            {
                Drawing.DrawRounded(g, UiTheme.Pen(Palette.Accent, PxF(1.5f)), bounds, PxF(radius));
            }
        }

        /// <inheritdoc />
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            pevent.Graphics.Clear(Surface);
        }

        /// <inheritdoc />
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }
    }
}
