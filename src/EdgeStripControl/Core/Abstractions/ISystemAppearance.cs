namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Reads the Windows light/dark settings (read-only).</summary>
    internal interface ISystemAppearance
    {
        /// <summary>Returns whether Windows apps use dark mode ("Choose your default app mode").</summary>
        /// <returns><see langword="true"/> for dark; <see langword="false"/> for light or if unknown.</returns>
        bool AppsUseDarkMode();

        /// <summary>
        /// Returns whether the taskbar uses dark mode ("Choose your default Windows mode"), which decides the tray
        /// icon version.
        /// </summary>
        /// <returns><see langword="true"/> for dark or if unknown; <see langword="false"/> for light.</returns>
        bool TaskbarUsesDarkMode();

        /// <summary>
        /// Returns the system DPI: the DPI that Windows uses to turn font point sizes into pixels (the primary
        /// monitor's DPI at sign-in).
        /// </summary>
        /// <returns>The system DPI, for example 144 at 150% scaling, or 0 if not known yet.</returns>
        int SystemDpi();
    }
}
