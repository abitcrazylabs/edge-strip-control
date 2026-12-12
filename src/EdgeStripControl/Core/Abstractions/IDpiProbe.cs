using System;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// Reads DPI information (read-only) for the Diagnostics tab, used to investigate text scaling on
    /// monitors with different scaling, and for the startup check of the configuration file.
    /// </summary>
    internal interface IDpiProbe
    {
        /// <summary>Describes the system DPI, the window's DPI, and the thread's DPI awareness, in English.</summary>
        /// <param name="window">The window handle, or <see cref="IntPtr.Zero"/>.</param>
        /// <returns>One line of text.</returns>
        string Describe(IntPtr window);

        /// <summary>Returns whether the calling thread is per-monitor DPI aware.</summary>
        /// <returns><see langword="true"/> if the thread is per-monitor DPI aware.</returns>
        bool IsPerMonitorAware();
    }
}
