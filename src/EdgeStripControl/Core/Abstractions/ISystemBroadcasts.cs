using System;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Power events reported by Windows.</summary>
    internal enum SystemPowerEvent
    {
        /// <summary>The computer is going to sleep or hibernate (PBT_APMSUSPEND).</summary>
        Suspending = 0,

        /// <summary>The computer woke up, for any reason (PBT_APMRESUMEAUTOMATIC).</summary>
        ResumedAutomatic = 1,

        /// <summary>
        /// The computer woke up because of the user (PBT_APMRESUMESUSPEND; follows <see cref="ResumedAutomatic"/>).
        /// </summary>
        ResumedByUser = 2,

        /// <summary>The display turned off (GUID_CONSOLE_DISPLAY_STATE = 0).</summary>
        DisplayOff = 3,

        /// <summary>The display turned on (GUID_CONSOLE_DISPLAY_STATE = 1); also reported once right after registration.</summary>
        DisplayOn = 4,

        /// <summary>The display was dimmed (GUID_CONSOLE_DISPLAY_STATE = 2).</summary>
        DisplayDimmed = 5,
    }

    /// <summary>
    /// Event data for a Windows power event.
    /// </summary>
    internal sealed class SystemPowerEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="SystemPowerEventArgs"/> class.</summary>
        /// <param name="powerEvent">The event.</param>
        public SystemPowerEventArgs(SystemPowerEvent powerEvent)
        {
            PowerEvent = powerEvent;
        }

        /// <summary>Gets the event.</summary>
        public SystemPowerEvent PowerEvent { get; }
    }

    /// <summary>
    /// Windows messages that are broadcast to all top-level windows: system setting changes (such as light/dark
    /// mode), power events, display configuration changes, and the request of a second instance to show the main
    /// window.
    /// </summary>
    internal interface ISystemBroadcasts : IDisposable
    {
        /// <summary>
        /// Raised on the UI thread after Windows announced a setting change (WM_SETTINGCHANGE).
        /// </summary>
        event EventHandler? SettingsChanged;

        /// <summary>
        /// Raised on the UI thread when another start of the program asked to show the main window.
        /// </summary>
        event EventHandler? ShowMainWindowRequested;

        /// <summary>
        /// Raised on the UI thread for sleep, resume, and display on/off notifications (WM_POWERBROADCAST).
        /// </summary>
        event EventHandler<SystemPowerEventArgs>? PowerEvent;

        /// <summary>
        /// Raised on the UI thread after the display configuration changed (WM_DISPLAYCHANGE), for example when a
        /// display cable was connected or disconnected.
        /// </summary>
        event EventHandler? DisplayChanged;

        /// <summary>
        /// Gets a value indicating whether Windows accepted the display on/off notification registration.
        /// </summary>
        bool DisplayNotificationsRegistered { get; }
    }
}
