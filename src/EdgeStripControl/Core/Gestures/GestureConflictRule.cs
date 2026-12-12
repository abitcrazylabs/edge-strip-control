using System;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Gestures
{
    /// <summary>Decides whether the Settings page warns that Windows may use the chosen swipe gesture too.</summary>
    internal static class GestureConflictRule
    {
        /// <summary>Returns whether the warning is shown.</summary>
        /// <param name="gestures">The gesture settings.</param>
        /// <param name="isWindows11">Whether this is Windows 11 or later (Windows 10 has no such system gestures).</param>
        /// <param name="windowsSwitch">The state of the Windows "Three- and four-finger touch gestures" switch.</param>
        /// <returns><see langword="true"/> if the gesture is on, this is Windows 11, three or four fingers are chosen (any direction), and the Windows switch is not known to be off (on, or unreadable).</returns>
        public static bool ShouldWarn(GestureSettings gestures, bool isWindows11, WindowsTouchGestures windowsSwitch)
        {
            if (gestures is null)
            {
                throw new ArgumentNullException(nameof(gestures));
            }

            return gestures.Enabled
                && isWindows11
                && gestures.ConflictsWithWindowsGestures
                && windowsSwitch != WindowsTouchGestures.Off;
        }
    }
}
