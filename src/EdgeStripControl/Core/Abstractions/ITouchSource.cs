using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Gestures;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// Event data for one touch report of the XENEON EDGE touch screen.
    /// </summary>
    internal sealed class TouchReportEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="TouchReportEventArgs"/> class.</summary>
        /// <param name="timeMs">A monotonic time in milliseconds.</param>
        /// <param name="contacts">The contacts in the report.</param>
        public TouchReportEventArgs(long timeMs, IReadOnlyList<TouchContact> contacts)
        {
            TimeMs = timeMs;
            Contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
        }

        /// <summary>Gets a monotonic time in milliseconds.</summary>
        public long TimeMs { get; }

        /// <summary>Gets the contacts in the report.</summary>
        public IReadOnlyList<TouchContact> Contacts { get; }
    }

    /// <summary>Receives touch reports from one touch screen through Raw Input.</summary>
    internal interface ITouchSource : IDisposable
    {
        /// <summary>
        /// Raised for each report of the selected touch screen.
        /// </summary>
        event EventHandler<TouchReportEventArgs>? ReportReceived;

        /// <summary>Gets a value indicating whether touch input is registered.</summary>
        bool IsListening { get; }

        /// <summary>Gets the Windows error code of the last failed registration, or 0.</summary>
        int LastError { get; }

        /// <summary>Gets the number of reports from the selected touch screen since listening started.</summary>
        int DeviceReports { get; }

        /// <summary>Gets the number of reports from other touch screens that were dropped.</summary>
        int IgnoredReports { get; }

        /// <summary>Gets the number of reports from the selected touch screen that could not be read.</summary>
        int UnreadableReports { get; }

        /// <summary>Gets the local time of the last report from the selected touch screen, if any.</summary>
        DateTime? LastDeviceReport { get; }

        /// <summary>Gets the number of finger slots in one report of the selected touch screen (0 until known).</summary>
        int ContactSlots { get; }

        /// <summary>Gets a value indicating whether the reports have a contact count field (hybrid mode).</summary>
        bool HasContactCount { get; }

        /// <summary>Starts receiving touch input and selects the touch screen whose reports are passed on.</summary>
        /// <param name="touchDevicePath">The device interface path of the touch screen (memory only).</param>
        /// <returns><see langword="true"/> if Windows accepted the registration.</returns>
        bool Start(string touchDevicePath);

        /// <summary>Stops receiving touch input.</summary>
        void Stop();
    }

    /// <summary>
    /// State of the Windows 11 "Three- and four-finger touch gestures" switch.
    /// </summary>
    internal enum WindowsTouchGestures
    {
        /// <summary>The switch could not be read (for example on Windows 10).</summary>
        Unknown = 0,

        /// <summary>The switch is off: Windows does not use three- and four-finger gestures.</summary>
        Off = 1,

        /// <summary>The switch is on.</summary>
        On = 2,
    }

    /// <summary>Reads the Windows 11 "Three- and four-finger touch gestures" switch.</summary>
    internal interface ITouchGestureSettings
    {
        /// <summary>Reads the switch.</summary>
        /// <returns>The state, or <see cref="WindowsTouchGestures.Unknown"/> if it cannot be read.</returns>
        WindowsTouchGestures Read();
    }
}
