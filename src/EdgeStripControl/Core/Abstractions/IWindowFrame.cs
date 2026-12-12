using System;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// Sets how Windows draws a window's frame: dark or light title bar, and rounded corners on Windows 11.
    /// Unsupported settings on older Windows versions are skipped.
    /// </summary>
    internal interface IWindowFrame
    {
        /// <summary>
        /// Applies the frame of a normal window or dialog: title bar color and rounded corners.
        /// </summary>
        /// <param name="window">The window handle.</param>
        /// <param name="dark">Whether the title bar is dark.</param>
        void ApplyWindow(IntPtr window, bool dark);

        /// <summary>
        /// Applies small rounded corners to a pop-up such as a menu (Windows 11 only).
        /// </summary>
        /// <param name="window">The window handle.</param>
        void ApplyPopup(IntPtr window);
    }
}
