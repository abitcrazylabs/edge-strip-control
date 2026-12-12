using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.UI.Theme
{
    /// <summary>The current appearance and a cache of the brushes and pens drawn with it.</summary>
    internal static class UiTheme
    {
        private static readonly Dictionary<Color, SolidBrush> Brushes = new Dictionary<Color, SolidBrush>();
        private static readonly Dictionary<KeyValuePair<Color, float>, Pen> Pens = new Dictionary<KeyValuePair<Color, float>, Pen>();

        /// <summary>
        /// Raised after the appearance changed.
        /// </summary>
        public static event EventHandler? Changed;

        /// <summary>
        /// Gets the current palette.
        /// </summary>
        public static ThemePalette Current { get; private set; } = ThemePalette.Light;

        /// <summary>
        /// Gets or sets the service that colors window title bars and rounds corners (set once by the composition
        /// root; <see langword="null"/> leaves the Windows defaults).
        /// </summary>
        public static IWindowFrame? Frame { get; set; }

        /// <summary>
        /// Applies the current appearance to a window's frame: title bar color and, on Windows 11, rounded corners.
        /// </summary>
        /// <param name="window">The window.</param>
        public static void ApplyFrame(Form window)
        {
            if (window is not null && window.IsHandleCreated)
            {
                Frame?.ApplyWindow(window.Handle, Current.IsDark);
            }
        }

        /// <summary>
        /// Applies small rounded corners (Windows 11) to a pop-up such as a menu.
        /// </summary>
        /// <param name="popup">The pop-up control.</param>
        public static void ApplyPopupFrame(Control popup)
        {
            if (popup is not null && popup.IsHandleCreated)
            {
                Frame?.ApplyPopup(popup.Handle);
            }
        }

        /// <summary>Switches the appearance.</summary>
        /// <param name="dark"><see langword="true"/> for dark; <see langword="false"/> for light.</param>
        public static void Apply(bool dark)
        {
            ThemePalette palette = dark ? ThemePalette.Dark : ThemePalette.Light;
            if (ReferenceEquals(palette, Current))
            {
                return;
            }

            Current = palette;
            ReleaseCache();
            Changed?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>Returns a cached solid brush.</summary>
        /// <param name="color">The color.</param>
        /// <returns>The brush.</returns>
        public static SolidBrush Brush(Color color)
        {
            if (!Brushes.TryGetValue(color, out SolidBrush? brush))
            {
                brush = new SolidBrush(color);
                Brushes.Add(color, brush);
            }

            return brush;
        }

        /// <summary>Returns a cached pen.</summary>
        /// <param name="color">The color.</param>
        /// <param name="width">The width in pixels.</param>
        /// <returns>The pen.</returns>
        public static Pen Pen(Color color, float width)
        {
            var key = new KeyValuePair<Color, float>(color, width);
            if (!Pens.TryGetValue(key, out Pen? pen))
            {
                pen = new Pen(color, width);
                Pens.Add(key, pen);
            }

            return pen;
        }

        /// <summary>
        /// Releases all cached brushes and pens (on appearance change and at exit).
        /// </summary>
        public static void ReleaseCache()
        {
            foreach (SolidBrush brush in Brushes.Values)
            {
                brush.Dispose();
            }

            foreach (Pen pen in Pens.Values)
            {
                pen.Dispose();
            }

            Brushes.Clear();
            Pens.Clear();
        }
    }
}
