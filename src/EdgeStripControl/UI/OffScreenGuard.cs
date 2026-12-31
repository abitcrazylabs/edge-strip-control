using System;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.UI
{
    /// <summary>Keeps this program's windows off a XENEON EDGE that is turned off.</summary>
    internal static class OffScreenGuard
    {
        private static string? _turnedOffMonitor;

        /// <summary>Raised when <see cref="TurnedOffMonitor"/> changed.</summary>
        public static event EventHandler? Changed;

        /// <summary>
        /// Gets or sets the GDI name of the monitor that is turned off (for example \\.\DISPLAY2), or <see langword="null"/>.
        /// </summary>
        public static string? TurnedOffMonitor
        {
            get => _turnedOffMonitor;
            set
            {
                if (!string.Equals(_turnedOffMonitor, value, StringComparison.OrdinalIgnoreCase))
                {
                    _turnedOffMonitor = value;
                    Changed?.Invoke(null, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// Returns the screen a window should move to because its top edge is on the monitor that is turned off.
        /// </summary>
        /// <param name="window">The window.</param>
        /// <returns>The screen, or <see langword="null"/> if the window can stay or no other screen is active.</returns>
        public static Screen? FindTarget(Form window)
        {
            if (window is null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            if (_turnedOffMonitor is null || window.WindowState == FormWindowState.Minimized)
            {
                return null;
            }

            Screen current = Screen.FromPoint(new Point(window.Left + (window.Width / 2), window.Top));
            Screen[] screens = Screen.AllScreens;
            return Find(screens, OffScreenRule.MoveTo(current.DeviceName, _turnedOffMonitor, Screen.PrimaryScreen.DeviceName, Names(screens)));
        }

        /// <summary>
        /// Returns the primary screen, or another one if the primary screen is turned off.
        /// </summary>
        /// <returns>The screen.</returns>
        public static Screen VisibleScreen()
        {
            Screen primary = Screen.PrimaryScreen;
            Screen[] screens = Screen.AllScreens;
            return Find(screens, OffScreenRule.Visible(_turnedOffMonitor, primary.DeviceName, Names(screens))) ?? primary;
        }

        private static string[] Names(Screen[] screens)
        {
            return Array.ConvertAll(screens, screen => screen.DeviceName);
        }

        private static Screen? Find(Screen[] screens, string? name)
        {
            return name is null ? null : Array.Find(screens, screen => string.Equals(screen.DeviceName, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
