using System;
using System.Runtime.InteropServices;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>user32.dll DPI queries (read-only), used by the Diagnostics tab.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>
        /// Returns the system DPI as seen by the calling thread.
        /// </summary>
        /// <returns>The system DPI.</returns>
        [DllImport("user32.dll")]
        public static extern uint GetDpiForSystem();

        /// <summary>
        /// Returns the DPI of a window.
        /// </summary>
        /// <param name="window">The window handle.</param>
        /// <returns>The DPI, or 0 for an invalid window.</returns>
        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr window);

        /// <summary>
        /// Returns the DPI awareness context of the calling thread.
        /// </summary>
        /// <returns>The DPI awareness context handle.</returns>
        [DllImport("user32.dll")]
        public static extern IntPtr GetThreadDpiAwarenessContext();

        /// <summary>
        /// Returns the DPI awareness of a DPI awareness context: 0 unaware, 1 system aware, 2 per-monitor aware.
        /// </summary>
        /// <param name="context">The DPI awareness context.</param>
        /// <returns>The DPI awareness, or -1 if invalid.</returns>
        [DllImport("user32.dll")]
        public static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);
    }
}
