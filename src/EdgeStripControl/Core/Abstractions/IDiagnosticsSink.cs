using System;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Kinds of diagnostic events.</summary>
    internal enum DiagnosticKind
    {
        /// <summary>A report was sent to the control channel.</summary>
        PacketSent = 0,

        /// <summary>A matching response was received.</summary>
        PacketReceived = 1,

        /// <summary>A report that does not answer the current request was skipped.</summary>
        PacketSkipped = 2,

        /// <summary>A request was rejected by the allow-list or deny-list and not sent.</summary>
        RequestRejected = 3,

        /// <summary>No response within the timeout.</summary>
        ReadTimeout = 4,

        /// <summary>A reading looked like a device that is not ready and is read again.</summary>
        SuspiciousReading = 5,

        /// <summary>A response failed validation.</summary>
        InvalidResponse = 6,

        /// <summary>Device discovery finished.</summary>
        DiscoveryCompleted = 7,

        /// <summary>The device state changed.</summary>
        StateChanged = 8,

        /// <summary>A supported device was attached (system notification).</summary>
        DeviceArrived = 9,

        /// <summary>A supported device was removed (system notification).</summary>
        DeviceRemoved = 10,

        /// <summary>An I/O error occurred on the control channel.</summary>
        IoError = 11,

        /// <summary>A VCP code was read through DDC/CI.</summary>
        DdcRead = 12,

        /// <summary>A VCP code was written through DDC/CI.</summary>
        DdcWrite = 13,

        /// <summary>A DDC/CI call failed or was rejected.</summary>
        DdcFailed = 14,

        /// <summary>The screen power state changed.</summary>
        PowerChanged = 15,

        /// <summary>Touch input was registered, removed, or refused.</summary>
        TouchInput = 16,

        /// <summary>A touch sequence on the XENEON EDGE finished.</summary>
        Gesture = 17,

        /// <summary>Windows reported a power event (sleep, resume, display on/off).</summary>
        SystemPower = 18,
    }

    /// <summary>Receives diagnostic events.</summary>
    internal interface IDiagnosticsSink
    {
        /// <summary>Gets a value indicating whether events are recorded.</summary>
        bool IsEnabled { get; }

        /// <summary>Records an event.</summary>
        /// <param name="kind">The event kind.</param>
        /// <param name="detail">Optional technical detail (not localized).</param>
        void Record(DiagnosticKind kind, string? detail);
    }

    /// <summary>
    /// A diagnostic event with its local time.
    /// </summary>
    internal sealed class DiagnosticEntry
    {
        /// <summary>Initializes a new instance of the <see cref="DiagnosticEntry"/> class.</summary>
        /// <param name="time">The local time of the event.</param>
        /// <param name="kind">The event kind.</param>
        /// <param name="detail">Optional technical detail.</param>
        public DiagnosticEntry(DateTime time, DiagnosticKind kind, string? detail)
        {
            Time = time;
            Kind = kind;
            Detail = detail;
        }

        /// <summary>Gets the local time of the event.</summary>
        public DateTime Time { get; }

        /// <summary>Gets the event kind.</summary>
        public DiagnosticKind Kind { get; }

        /// <summary>Gets the optional technical detail.</summary>
        public string? Detail { get; }
    }
}
