using System;
using System.Runtime.InteropServices;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>
    /// user32.dll and dwmapi.dll declarations for window appearance (dark title bar, rounded corners), the
    /// single-instance "show the main window" message, and power notifications.
    /// </summary>
    internal static partial class NativeMethods
    {
        /// <summary>WM_SETTINGCHANGE: broadcast when a system setting (such as light/dark mode) changes.</summary>
        public const int WmSettingChange = 0x001A;

        /// <summary>
        /// WM_DISPLAYCHANGE: broadcast to all top-level windows after the display configuration changed (a monitor was
        /// connected, disconnected, enabled, or disabled, or a resolution changed).
        /// </summary>
        public const int WmDisplayChange = 0x007E;

        /// <summary>DWMWA_USE_IMMERSIVE_DARK_MODE: dark title bar.</summary>
        public const int DwmwaUseImmersiveDarkMode = 20;

        /// <summary>DWMWA_WINDOW_CORNER_PREFERENCE: corner rounding (Windows 11, build 22000 and later).</summary>
        public const int DwmwaWindowCornerPreference = 33;

        /// <summary>DWMWCP_ROUND: normal rounded corners.</summary>
        public const int DwmwcpRound = 2;

        /// <summary>DWMWCP_ROUNDSMALL: small rounded corners (menus).</summary>
        public const int DwmwcpRoundSmall = 3;

        /// <summary>WS_POPUP window style.</summary>
        public const int WsPopup = unchecked((int)0x80000000);

        /// <summary>WS_EX_TOOLWINDOW: never shown in Alt+Tab or the taskbar.</summary>
        public const int WsExToolWindow = 0x00000080;

        /// <summary>ASFW_ANY: allow any process to bring a window to the foreground (once).</summary>
        public const int AsfwAny = -1;

        /// <summary>SWP_NOSIZE.</summary>
        public const uint SwpNoSize = 0x0001;

        /// <summary>SWP_NOMOVE.</summary>
        public const uint SwpNoMove = 0x0002;

        /// <summary>SWP_NOZORDER.</summary>
        public const uint SwpNoZOrder = 0x0004;

        /// <summary>SWP_NOACTIVATE.</summary>
        public const uint SwpNoActivate = 0x0010;

        /// <summary>SWP_FRAMECHANGED: redraw the non-client area (title bar).</summary>
        public const uint SwpFrameChanged = 0x0020;

        /// <summary>HWND_BROADCAST: post to every top-level window of the session.</summary>
        public static readonly IntPtr HwndBroadcast = new IntPtr(0xFFFF);

        /// <summary>WM_POWERBROADCAST: power management events (winuser.h).</summary>
        public const int WmPowerBroadcast = 0x0218;

        /// <summary>PBT_APMSUSPEND: the computer is about to sleep or hibernate.</summary>
        public const int PbtApmSuspend = 0x0004;

        /// <summary>
        /// PBT_APMRESUMESUSPEND: resumed because of user input (after <see cref="PbtApmResumeAutomatic"/>).
        /// </summary>
        public const int PbtApmResumeSuspend = 0x0007;

        /// <summary>PBT_APMRESUMEAUTOMATIC: resumed, for any reason.</summary>
        public const int PbtApmResumeAutomatic = 0x0012;

        /// <summary>PBT_POWERSETTINGCHANGE: a registered power setting changed; lParam points to POWERBROADCAST_SETTING.</summary>
        public const int PbtPowerSettingChange = 0x8013;

        /// <summary>Offset of POWERBROADCAST_SETTING.DataLength (after the 16-byte GUID).</summary>
        public const int PowerSettingDataLengthOffset = 16;

        /// <summary>Offset of POWERBROADCAST_SETTING.Data.</summary>
        public const int PowerSettingDataOffset = 20;

        /// <summary>
        /// GUID_CONSOLE_DISPLAY_STATE (Windows 8 and later): the console display is off (0), on (1), or dimmed (2).
        /// </summary>
        public static readonly Guid GuidConsoleDisplayState = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

        /// <summary>Sets a window attribute managed by the Desktop Window Manager.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="attribute">The attribute, such as <see cref="DwmwaUseImmersiveDarkMode"/>.</param>
        /// <param name="value">The value (a 32-bit integer for the attributes used here).</param>
        /// <param name="size">The size of <paramref name="value"/> in bytes (4).</param>
        /// <returns>0 (S_OK) on success.</returns>
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        /// <summary>
        /// Changes a window's position or frame; used only with <see cref="SwpFrameChanged"/> to redraw the title
        /// bar.
        /// </summary>
        /// <param name="window">The window handle.</param>
        /// <param name="insertAfter"><see cref="IntPtr.Zero"/> (ignored with <see cref="SwpNoZOrder"/>).</param>
        /// <param name="x">Ignored with <see cref="SwpNoMove"/>.</param>
        /// <param name="y">Ignored with <see cref="SwpNoMove"/>.</param>
        /// <param name="width">Ignored with <see cref="SwpNoSize"/>.</param>
        /// <param name="height">Ignored with <see cref="SwpNoSize"/>.</param>
        /// <param name="flags">SWP_* flags.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        /// <summary>
        /// Returns a message number that is unique in the session for the given name.
        /// </summary>
        /// <param name="name">The message name.</param>
        /// <returns>The message number (0xC000–0xFFFF), or 0 on failure.</returns>
        [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegisterWindowMessage(string name);

        /// <summary>Posts a message without waiting.</summary>
        /// <param name="window">The window, or <see cref="HwndBroadcast"/>.</param>
        /// <param name="message">The message.</param>
        /// <param name="wParam">First parameter (unused, zero).</param>
        /// <param name="lParam">Second parameter (unused, zero).</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// Lets another process bring its window to the foreground (used by a second instance, which has the
        /// foreground right because the user just started it).
        /// </summary>
        /// <param name="processId"><see cref="AsfwAny"/>.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AllowSetForegroundWindow(int processId);

        /// <summary>
        /// Registers a window for notifications of one power setting (sent as WM_POWERBROADCAST with
        /// <see cref="PbtPowerSettingChange"/>).
        /// </summary>
        /// <param name="recipient">The window handle.</param>
        /// <param name="powerSetting">The power setting, such as <see cref="GuidConsoleDisplayState"/>.</param>
        /// <param name="flags"><see cref="DeviceNotifyWindowHandle"/>.</param>
        /// <returns>The registration handle, or <see cref="IntPtr.Zero"/> on failure.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid powerSetting, uint flags);

        /// <summary>Ends a registration made with <see cref="RegisterPowerSettingNotification"/>.</summary>
        /// <param name="handle">The registration handle.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterPowerSettingNotification(IntPtr handle);
    }
}
