using System;
using System.Globalization;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// Reads DPI information through user32 (read-only), for the Diagnostics tab and the startup check of the
    /// configuration file.
    /// </summary>
    internal sealed class DpiProbe : IDpiProbe
    {
        /// <summary>DPI_AWARENESS_PER_MONITOR_AWARE (winuser.h); Per-Monitor V2 also reports this value.</summary>
        private const int PerMonitorAware = 2;

        /// <inheritdoc />
        public string Describe(IntPtr window)
        {
            uint system = NativeMethods.GetDpiForSystem();
            uint windowDpi = window != IntPtr.Zero ? NativeMethods.GetDpiForWindow(window) : 0;
            int awareness = NativeMethods.GetAwarenessFromDpiAwarenessContext(NativeMethods.GetThreadDpiAwarenessContext());
            return string.Format(
                CultureInfo.InvariantCulture,
                "GetDpiForSystem={0} GetDpiForWindow={1} threadAwareness={2}",
                system,
                windowDpi,
                awareness);
        }

        /// <inheritdoc />
        public bool IsPerMonitorAware()
        {
            return NativeMethods.GetAwarenessFromDpiAwarenessContext(NativeMethods.GetThreadDpiAwarenessContext()) == PerMonitorAware;
        }
    }
}
