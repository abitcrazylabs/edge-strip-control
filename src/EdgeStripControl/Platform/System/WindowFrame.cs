using System;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.System
{
    /// <summary>Sets the title bar color and corner rounding through the Desktop Window Manager.</summary>
    internal sealed class WindowFrame : IWindowFrame
    {
        /// <summary>
        /// First build that supports <see cref="NativeMethods.DwmwaUseImmersiveDarkMode"/> = 20 (Windows 10 2004).
        /// </summary>
        private const int DarkTitleBarFirstBuild = 19041;

        /// <summary>First Windows 11 build (corner preference).</summary>
        private const int RoundCornersFirstBuild = 22000;

        private readonly int _build;

        /// <summary>Initializes a new instance of the <see cref="WindowFrame"/> class.</summary>
        public WindowFrame()
        {
            OperatingSystem os = Environment.OSVersion;
            _build = os.Platform == PlatformID.Win32NT && os.Version.Major >= 10 ? os.Version.Build : 0;
        }

        /// <inheritdoc />
        public void ApplyWindow(IntPtr window, bool dark)
        {
            if (window == IntPtr.Zero)
            {
                return;
            }

            if (_build >= DarkTitleBarFirstBuild)
            {
                int value = dark ? 1 : 0;
                _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DwmwaUseImmersiveDarkMode, ref value, sizeof(int));

                // The title bar of a window that is already shown is redrawn only after a frame change.
                _ = NativeMethods.SetWindowPos(
                    window,
                    IntPtr.Zero,
                    0,
                    0,
                    0,
                    0,
                    NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate | NativeMethods.SwpFrameChanged);
            }

            SetCorners(window, NativeMethods.DwmwcpRound);
        }

        /// <inheritdoc />
        public void ApplyPopup(IntPtr window)
        {
            if (window != IntPtr.Zero)
            {
                SetCorners(window, NativeMethods.DwmwcpRoundSmall);
            }
        }

        private void SetCorners(IntPtr window, int preference)
        {
            if (_build >= RoundCornersFirstBuild)
            {
                int value = preference;
                _ = NativeMethods.DwmSetWindowAttribute(window, NativeMethods.DwmwaWindowCornerPreference, ref value, sizeof(int));
            }
        }
    }
}
