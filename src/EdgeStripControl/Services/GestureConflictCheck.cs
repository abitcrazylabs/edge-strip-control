using System;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Gestures;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>Decides whether to warn that Windows uses the chosen swipe gesture too.</summary>
    internal static class GestureConflictCheck
    {
        /// <summary>First Windows build number of Windows 11.</summary>
        private const int Windows11FirstBuild = 22000;

        /// <summary>Gets a value indicating whether this is Windows 11 or later.</summary>
        public static bool IsWindows11
        {
            get
            {
                OperatingSystem os = Environment.OSVersion;
                return os.Platform == PlatformID.Win32NT && os.Version.Major >= 10 && os.Version.Build >= Windows11FirstBuild;
            }
        }

        /// <summary>Returns whether the warning is shown for a gesture setting.</summary>
        /// <param name="gestures">The gesture settings.</param>
        /// <param name="windowsSwitch">The Windows "Three- and four-finger touch gestures" switch, as last read.</param>
        /// <returns><see langword="true"/> if the gesture is on, this is Windows 11, three or four fingers are chosen, and the Windows switch is not known to be off.</returns>
        public static bool ShouldWarn(GestureSettings gestures, WindowsTouchGestures windowsSwitch)
        {
            return GestureConflictRule.ShouldWarn(gestures, IsWindows11, windowsSwitch);
        }
    }
}
