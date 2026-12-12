using System;
using System.Security;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Platform.Native;
using Microsoft.Win32;

namespace EdgeStripControl.Platform.System
{
    /// <summary>Reads the Windows light/dark app and taskbar modes from HKCU.</summary>
    internal sealed class SystemAppearance : ISystemAppearance
    {
        /// <summary>Per-user personalization key.</summary>
        private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        /// <summary>DWORD: 1 = apps use light mode, 0 = dark mode.</summary>
        private const string AppsUseLightThemeValue = "AppsUseLightTheme";

        /// <summary>DWORD: 1 = Windows (taskbar) uses light mode, 0 = dark mode.</summary>
        private const string SystemUsesLightThemeValue = "SystemUsesLightTheme";

        /// <inheritdoc />
        public bool AppsUseDarkMode()
        {
            return ReadDword(AppsUseLightThemeValue) is int light && light == 0;
        }

        /// <inheritdoc />
        public bool TaskbarUsesDarkMode()
        {
            return !(ReadDword(SystemUsesLightThemeValue) is int light && light == 1);
        }

        /// <inheritdoc />
        public int SystemDpi()
        {
            // Windows Forms switches the UI thread to per-monitor DPI awareness only when it creates its first
            // windows; before that GetDpiForSystem returns 96.
            const int PerMonitorAware = 2;
            if (NativeMethods.GetAwarenessFromDpiAwarenessContext(NativeMethods.GetThreadDpiAwarenessContext()) != PerMonitorAware)
            {
                return 0;
            }

            uint dpi = NativeMethods.GetDpiForSystem();
            return dpi > 0 ? (int)dpi : 0;
        }

        private static int? ReadDword(string valueName)
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKey, writable: false))
                {
                    return key?.GetValue(valueName) is int value ? value : (int?)null;
                }
            }
            catch (SecurityException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
