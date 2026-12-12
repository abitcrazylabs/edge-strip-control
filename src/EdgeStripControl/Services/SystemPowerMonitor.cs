using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// A Windows power event with its local time.
    /// </summary>
    internal sealed class SystemPowerRecord
    {
        /// <summary>Initializes a new instance of the <see cref="SystemPowerRecord"/> class.</summary>
        /// <param name="time">The local time of the event.</param>
        /// <param name="powerEvent">The event.</param>
        public SystemPowerRecord(DateTime time, SystemPowerEvent powerEvent)
        {
            Time = time;
            PowerEvent = powerEvent;
        }

        /// <summary>Gets the local time of the event.</summary>
        public DateTime Time { get; }

        /// <summary>Gets the event.</summary>
        public SystemPowerEvent PowerEvent { get; }
    }

    /// <summary>
    /// Follows the Windows power events and, after the computer woke up, reads everything again once: the display
    /// values, the screen power, touch input (registered again), and the touch mapping.
    /// </summary>
    internal sealed class SystemPowerMonitor : IDisposable
    {
        /// <summary>How many events are kept (a few bytes each).</summary>
        private const int MaxRecords = 20;

        /// <summary>
        /// Wait after a wake-up before reading: USB devices settle, and DDC/CI answers about 1.2 s after the display
        /// is on.
        /// </summary>
        private static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(2);

        private readonly ISystemBroadcasts _broadcasts;
        private readonly DeviceManager _devices;
        private readonly PowerService _power;
        private readonly GestureService _gestures;
        private readonly IDiagnosticsSink _diagnostics;
        private readonly Queue<SystemPowerRecord> _records = new Queue<SystemPowerRecord>();
        private readonly ResumeTrigger _trigger = new ResumeTrigger();
        private int _request;
        private int _displayRequest;
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="SystemPowerMonitor"/> class.</summary>
        /// <param name="broadcasts">The source of the power events.</param>
        /// <param name="devices">The devices, read again after a wake-up.</param>
        /// <param name="power">The screen power, read again after a wake-up.</param>
        /// <param name="gestures">Touch input (registered again) and the touch mapping (checked again) after a wake-up.</param>
        /// <param name="diagnostics">Receives a diagnostic event for each power event and each wake-up handling.</param>
        public SystemPowerMonitor(ISystemBroadcasts broadcasts, DeviceManager devices, PowerService power, GestureService gestures, IDiagnosticsSink diagnostics)
        {
            _broadcasts = broadcasts ?? throw new ArgumentNullException(nameof(broadcasts));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _gestures = gestures ?? throw new ArgumentNullException(nameof(gestures));
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
            _broadcasts.PowerEvent += OnPowerEvent;
            _broadcasts.DisplayChanged += OnDisplayChanged;
        }

        /// <summary>
        /// Raised on the UI thread after a power event was recorded or a wake-up was handled.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>Gets a value indicating whether Windows accepted the display on/off notification registration.</summary>
        public bool DisplayNotificationsRegistered => _broadcasts.DisplayNotificationsRegistered;

        /// <summary>
        /// Gets a summary of the last wake-up handling (English, for the Diagnostics tab), or <see langword="null"/>.
        /// </summary>
        public string? LastHandling { get; private set; }

        /// <summary>
        /// Returns the recorded events, oldest first.
        /// </summary>
        /// <returns>A copy of the recorded events.</returns>
        public IReadOnlyList<SystemPowerRecord> Snapshot()
        {
            return _records.ToArray();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _request++;
            _displayRequest++;
            _broadcasts.PowerEvent -= OnPowerEvent;
            _broadcasts.DisplayChanged -= OnDisplayChanged;
            _records.Clear();
        }

        private async void OnPowerEvent(object? sender, SystemPowerEventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            if (_records.Count >= MaxRecords)
            {
                _records.Dequeue();
            }

            _records.Enqueue(new SystemPowerRecord(DateTime.Now, e.PowerEvent));
            _diagnostics.Record(DiagnosticKind.SystemPower, e.PowerEvent.ToString());
            Changed?.Invoke(this, EventArgs.Empty);

            ResumeDecision decision = _trigger.OnEvent(e.PowerEvent);
            if (decision == ResumeDecision.Cancel)
            {
                // Going to sleep again before the wait ended.
                _request++;
                _diagnostics.Record(DiagnosticKind.SystemPower, "wake-up handling canceled");
                return;
            }

            if (decision != ResumeDecision.Schedule)
            {
                return;
            }

            // One wait; a later event restarts it, so a burst of events is handled once.
            int request = ++_request;
            await Task.Delay(SettleDelay).ConfigureAwait(true);
            if (request != _request || _disposed)
            {
                return;
            }

            bool slept = _trigger.Executed();
            await HandleWakeUpAsync(e.PowerEvent, slept).ConfigureAwait(true);
        }

        private async void OnDisplayChanged(object? sender, EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            _diagnostics.Record(DiagnosticKind.SystemPower, "display configuration changed");

            // One wait (DDC/CI answers about 1.2 s after a display appears); a later change restarts it.
            int request = ++_displayRequest;
            await Task.Delay(SettleDelay).ConfigureAwait(true);
            if (request != _displayRequest || _disposed)
            {
                return;
            }

            await HandleDisplayChangeAsync().ConfigureAwait(true);
        }

        private async Task HandleDisplayChangeAsync()
        {
            if (_devices.Current is null)
            {
                // No unit is controlled: there is no screen power to read.
                return;
            }

            // Read-only: the monitors and touch screens are looked up again (without reconnecting), then the screen power
            // is read, which finds the unit's monitor again or reports that it is missing.
            bool touchChanged = await _devices.RefreshRelatedAsync().ConfigureAwait(true);
            if (_disposed)
            {
                return;
            }

            await _power.RefreshCurrentAsync().ConfigureAwait(true);
            if (_disposed)
            {
                return;
            }

            if (touchChanged)
            {
                _gestures.RestartTouch("display change");
            }

            _gestures.CheckTouchMapping();
            _diagnostics.Record(
                DiagnosticKind.SystemPower,
                string.Format(
                    CultureInfo.InvariantCulture,
                    "display change handled: power {0}, touch {1}, mapping {2}",
                    _power.Current?.State.ToString() ?? "n/a",
                    _gestures.ListenState,
                    _gestures.TouchMapping));
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private async Task HandleWakeUpAsync(SystemPowerEvent cause, bool slept)
        {
            _diagnostics.Record(DiagnosticKind.SystemPower, "wake-up handling (" + cause + (slept ? ", after sleep: connect again)" : ", display only: read again)"));

            // Read-only.
            if (slept)
            {
                await _devices.RescanAsync().ConfigureAwait(true);
            }
            else
            {
                await _devices.ResumeRefreshAsync().ConfigureAwait(true);
            }

            if (_disposed)
            {
                return;
            }

            // ...the screen power...
            await _power.RefreshCurrentAsync().ConfigureAwait(true);
            if (_disposed)
            {
                return;
            }

            // ...touch input, registered again (the touch screen may have a new handle), and the touch mapping.
            _gestures.RestartTouch("wake-up");
            _gestures.CheckTouchMapping();

            LastHandling = string.Format(
                CultureInfo.InvariantCulture,
                "{0:MM-dd HH:mm:ss} after {1} ({2}): device {3}, power {4}, touch {5}, mapping {6}",
                DateTime.Now,
                cause,
                slept ? "connected again" : "read again",
                _devices.State,
                _power.Current?.State.ToString() ?? "n/a",
                _gestures.ListenState,
                _gestures.TouchMapping);
            _diagnostics.Record(DiagnosticKind.SystemPower, "wake-up handled: " + LastHandling);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
