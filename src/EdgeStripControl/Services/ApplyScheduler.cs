using System;
using System.Threading;
using System.Threading.Tasks;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// Result of the last apply operation, shown in the main window's status line.
    /// </summary>
    internal enum ApplyStatus
    {
        /// <summary>Nothing pending; the screen has the shown values.</summary>
        UpToDate = 0,

        /// <summary>Changes are waiting (for the delay, or for Apply in manual mode).</summary>
        Pending = 1,

        /// <summary>Changes are being written.</summary>
        Applying = 2,

        /// <summary>The last changes were written and confirmed.</summary>
        Applied = 3,

        /// <summary>The last changes could not be applied; the screen keeps its previous values.</summary>
        Failed = 4,
    }

    /// <summary>
    /// Decides when display changes are written: after the user stops adjusting for the configured delay (automatic),
    /// or when the user presses Apply (manual).
    /// </summary>
    internal sealed class ApplyScheduler : IDisposable
    {
        private readonly DeviceManager _devices;
        private readonly SettingsService _settings;

        private CancellationTokenSource? _delay;
        private ApplyMode _mode;
        private bool _writing;
        private bool _flushRequested;
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="ApplyScheduler"/> class.</summary>
        /// <param name="devices">The device manager.</param>
        /// <param name="settings">The settings (apply mode, delay, device records).</param>
        public ApplyScheduler(DeviceManager devices, SettingsService settings)
        {
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _mode = _settings.Current.ApplyMode;
            _devices.Changed += OnDevicesChanged;
            _settings.Changed += OnSettingsChanged;
        }

        /// <summary>Raised on the UI thread when <see cref="Status"/> or <see cref="Pending"/> changed.</summary>
        public event EventHandler? Changed;

        /// <summary>Gets the result of the last operation.</summary>
        public ApplyStatus Status { get; private set; } = ApplyStatus.UpToDate;

        /// <summary>
        /// Gets the values chosen by the user that are not yet confirmed on the device, or <see langword="null"/>.
        /// </summary>
        public DisplaySettings? Pending { get; private set; }

        /// <summary>
        /// Gets the values to show: the pending values, or the device's values.
        /// </summary>
        public DisplaySettings? ShownValues => Pending ?? ReadyDevice()?.Settings;

        /// <summary>Changes one value.</summary>
        /// <param name="setting">The setting.</param>
        /// <param name="value">The new value (clamped to the legal range).</param>
        public void Set(DisplaySetting setting, byte value)
        {
            DisplaySettings? shown = ShownValues;
            if (shown is not null)
            {
                SetAll(shown.With(setting, value));
            }
        }

        /// <summary>
        /// Changes all values at once (for example, a preset).
        /// </summary>
        /// <param name="values">The new values.</param>
        public void SetAll(DisplaySettings values)
        {
            if (values is null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            EdgeController? device = ReadyDevice();
            if (_disposed || device is null)
            {
                return;
            }

            if (values.Equals(device.Settings) && !_writing)
            {
                // Moved back to what the device already has: nothing to write.
                CancelDelay();
                Pending = null;
                Status = ApplyStatus.UpToDate;
            }
            else
            {
                Pending = values;
                Status = ApplyStatus.Pending;
                if (_settings.Current.ApplyMode == ApplyMode.Auto)
                {
                    StartDelay();
                }
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Writes the pending values now (the Apply button, or a confirmed close in manual mode).
        /// </summary>
        /// <returns>A task that completes when the write is done.</returns>
        public Task ApplyNowAsync()
        {
            CancelDelay();
            return FlushAsync();
        }

        /// <summary>
        /// Drops the pending values; the device keeps its values.
        /// </summary>
        public void Discard()
        {
            CancelDelay();
            if (Pending is null)
            {
                return;
            }

            Pending = null;
            Status = ApplyStatus.UpToDate;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _devices.Changed -= OnDevicesChanged;
            _settings.Changed -= OnSettingsChanged;
            CancelDelay();
        }

        private EdgeController? ReadyDevice()
        {
            EdgeController? device = _devices.Current;
            return device is not null && device.State == DeviceState.Ready && device.Settings is not null ? device : null;
        }

        private async void StartDelay()
        {
            CancelDelay();
            var delay = new CancellationTokenSource();
            _delay = delay;
            try
            {
                await Task.Delay(_settings.Current.ApplyDelayMs, delay.Token).ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!ReferenceEquals(delay, _delay))
            {
                return;
            }

            _delay = null;
            delay.Dispose();
            await FlushAsync().ConfigureAwait(true);
        }

        private void CancelDelay()
        {
            CancellationTokenSource? delay = _delay;
            _delay = null;
            if (delay is not null)
            {
                delay.Cancel();
                delay.Dispose();
            }
        }

        private async Task FlushAsync()
        {
            if (_writing)
            {
                // A write is in progress; write the newer values right after it.
                _flushRequested = true;
                return;
            }

            _writing = true;
            try
            {
                do
                {
                    _flushRequested = false;
                    EdgeController? device = ReadyDevice();
                    DisplaySettings? target = Pending;
                    if (_disposed || device is null || target is null)
                    {
                        return;
                    }

                    Status = ApplyStatus.Applying;
                    Changed?.Invoke(this, EventArgs.Empty);

                    WriteOutcome outcome = await device.WriteAsync(target).ConfigureAwait(true);
                    bool newerChanges = !ReferenceEquals(Pending, target) && Pending is not null;
                    if (outcome == WriteOutcome.Applied || outcome == WriteOutcome.NoChange)
                    {
                        RememberApplied(device);
                        if (!newerChanges)
                        {
                            Pending = null;
                        }

                        Status = newerChanges ? ApplyStatus.Pending : ApplyStatus.Applied;
                        Changed?.Invoke(this, EventArgs.Empty);
                    }
                    else
                    {
                        // Fail safe: no retry; show the device's actual values again. If iCUE is
                        // running it may be the cause, and the user is told so.
                        if (outcome != WriteOutcome.Rejected)
                        {
                            _devices.CheckIcueAfterFailure();
                        }

                        CancelDelay();
                        Pending = null;
                        _flushRequested = false;
                        Status = ApplyStatus.Failed;
                        Changed?.Invoke(this, EventArgs.Empty);
                    }
                }
                while (_flushRequested);
            }
            finally
            {
                _writing = false;
            }
        }

        private void RememberApplied(EdgeController device)
        {
            DeviceRecord? record = _settings.Current.FindDevice(device.DeviceId);
            DisplaySettings? values = device.Settings;
            if (record is not null && values is not null && !values.Equals(record.LastApplied))
            {
                _settings.UpdateDevice(record.WithLastApplied(values));
            }
        }

        private void OnSettingsChanged(object? sender, EventArgs e)
        {
            ApplyMode mode = _settings.Current.ApplyMode;
            if (mode == _mode || _disposed)
            {
                return;
            }

            _mode = mode;
            if (mode == ApplyMode.Auto)
            {
                // Turning on automatic apply is a user action: pending changes are written after the delay.
                if (Pending is not null)
                {
                    StartDelay();
                }
            }
            else
            {
                // Back to manual: stop the delay; pending changes wait for Apply.
                CancelDelay();
            }
        }

        private void OnDevicesChanged(object? sender, EventArgs e)
        {
            if (ReadyDevice() is null && (Pending is not null || Status == ApplyStatus.Pending))
            {
                // The device is gone or not ready: pending changes cannot be applied.
                CancelDelay();
                Pending = null;
                Status = ApplyStatus.UpToDate;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
