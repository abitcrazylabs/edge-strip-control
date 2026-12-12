using System;
using System.Security;
using EdgeStripControl.Core.Abstractions;
using Microsoft.Win32;

namespace EdgeStripControl.Platform.Touch
{
    /// <summary>Reads the Windows 11 "Three- and four-finger touch gestures" switch from HKCU.</summary>
    internal sealed class TouchGestureSettings : ITouchGestureSettings
    {
        /// <summary>Per-user desktop settings key.</summary>
        private const string DesktopKey = @"Control Panel\Desktop";

        /// <summary>DWORD: 1 = the switch is on, 0 = off.</summary>
        private const string TouchGestureSettingValue = "TouchGestureSetting";

        /// <inheritdoc />
        public WindowsTouchGestures Read()
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(DesktopKey, writable: false))
                {
                    object? value = key?.GetValue(TouchGestureSettingValue);
                    if (value is int number)
                    {
                        return number == 0 ? WindowsTouchGestures.Off : number == 1 ? WindowsTouchGestures.On : WindowsTouchGestures.Unknown;
                    }

                    return WindowsTouchGestures.Unknown;
                }
            }
            catch (SecurityException)
            {
                return WindowsTouchGestures.Unknown;
            }
            catch (UnauthorizedAccessException)
            {
                return WindowsTouchGestures.Unknown;
            }
        }
    }
}
