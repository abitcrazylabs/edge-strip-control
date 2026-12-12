using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Pairing;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// The screen power state of one controlled XENEON EDGE (one per <see cref="EdgeController"/>).
    /// </summary>
    internal sealed class DevicePower
    {
        /// <summary>Initializes a new instance of the <see cref="DevicePower"/> class.</summary>
        /// <param name="device">The unit.</param>
        internal DevicePower(EdgeController device)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
        }

        /// <summary>Gets the unit.</summary>
        public EdgeController Device { get; }

        /// <summary>Gets the power state last read back from the hardware.</summary>
        public PowerState State { get; internal set; } = PowerState.Unknown;

        /// <summary>Gets a value indicating whether a power change is in progress.</summary>
        public bool IsBusy { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether a power change ended less than
        /// <see cref="EdgeProtocol.PowerChangeCooldown"/> ago; no new change is accepted until then.
        /// </summary>
        public bool IsCoolingDown { get; internal set; }

        /// <summary>
        /// Gets why the last power change failed (<see cref="PowerFailure.None"/> after a success).
        /// </summary>
        public PowerFailure LastFailure { get; internal set; }

        /// <summary>
        /// Gets the GDI name of the unit's monitor (for example \\.\DISPLAY2), or <see langword="null"/>.
        /// </summary>
        public string? MonitorName { get; internal set; }

        /// <summary>Gets the device interface path of the unit's monitor, or <see langword="null"/>.</summary>
        public string? MonitorDevicePath { get; internal set; }

        /// <summary>Gets how the monitor was identified.</summary>
        public PairingMethod MonitorMethod { get; internal set; }

        /// <summary>Gets the last VCP 0xD6 value read, or <see langword="null"/>.</summary>
        public uint? LastValue { get; internal set; }

        /// <summary>Gets the local time of the last successful read, or <see langword="null"/>.</summary>
        public DateTime? LastReadTime { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether the screen can be turned on or off now: the unit is connected, its power
        /// state was read back as on or off, no change is in progress, and the last change ended more than
        /// <see cref="EdgeProtocol.PowerChangeCooldown"/> ago.
        /// </summary>
        public bool CanChange => !IsBusy && !IsCoolingDown && Device.State == DeviceState.Ready && (State == PowerState.On || State == PowerState.Off);

        /// <summary>Gets or sets the read or change in progress.</summary>
        internal Task? Running { get; set; }

        /// <summary>Gets the time since the last read (for reads triggered by window focus).</summary>
        internal Stopwatch SinceLastRead { get; } = new Stopwatch();
    }

    /// <summary>Turns the screens on and off through DDC/CI and reads their power state back.</summary>
    internal sealed class PowerService : IDisposable
    {
        /// <summary>Minimum time between two reads triggered by the main window getting the focus.</summary>
        private static readonly TimeSpan FocusReadInterval = TimeSpan.FromSeconds(2);

        private readonly DeviceManager _devices;
        private readonly IPowerController _ddc;
        private readonly IDiagnosticsSink _diagnostics;
        private readonly Dictionary<EdgeController, DevicePower> _units = new Dictionary<EdgeController, DevicePower>();
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="PowerService"/> class.</summary>
        /// <param name="devices">The device manager.</param>
        /// <param name="ddc">DDC/CI access.</param>
        /// <param name="diagnostics">Receives diagnostic events.</param>
        public PowerService(DeviceManager devices, IPowerController ddc, IDiagnosticsSink diagnostics)
        {
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _ddc = ddc ?? throw new ArgumentNullException(nameof(ddc));
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
            _devices.Changed += OnDevicesChanged;
        }

        /// <summary>
        /// Raised on the UI thread when a power state, a busy flag, or a failure changed.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Gets the power state of the unit shown in the main window (#1), or <see langword="null"/> when it is not
        /// ready.
        /// </summary>
        public DevicePower? Current => _devices.Current is EdgeController device ? Get(device) : null;

        /// <summary>Gets the power state of a unit.</summary>
        /// <param name="device">The unit.</param>
        /// <returns>The power state, or <see langword="null"/> when the unit is not ready.</returns>
        public DevicePower? Get(EdgeController device)
        {
            return device is not null && _units.TryGetValue(device, out DevicePower? unit) ? unit : null;
        }

        /// <summary>
        /// Reads the power state of the current unit again.
        /// </summary>
        /// <returns>A task that completes when the read is done.</returns>
        public Task RefreshCurrentAsync()
        {
            DevicePower? unit = Current;
            return unit is null ? Task.CompletedTask : ReadAsync(unit);
        }

        /// <summary>
        /// Reads the power state of the current unit again unless it was read within the last two seconds
        /// (the main window got the focus).
        /// </summary>
        /// <returns>A task that completes when the read is done or skipped.</returns>
        public Task RefreshCurrentIfStaleAsync()
        {
            DevicePower? unit = Current;
            if (unit is null || (unit.SinceLastRead.IsRunning && unit.SinceLastRead.Elapsed < FocusReadInterval))
            {
                return Task.CompletedTask;
            }

            return ReadAsync(unit);
        }

        /// <summary>Turns the screen of the current unit on or off.</summary>
        /// <param name="on"><see langword="true"/> to turn it on; <see langword="false"/> for soft off.</param>
        /// <returns><see langword="true"/> if the read-back confirmed the new state.</returns>
        public Task<bool> SetCurrentAsync(bool on)
        {
            DevicePower? unit = Current;
            return unit is null ? Task.FromResult(false) : SetAsync(unit, on);
        }

        /// <summary>Turns the screen of a given unit on or off (the unit whose touch screen was swiped).</summary>
        /// <param name="device">The unit.</param>
        /// <param name="on"><see langword="true"/> to turn it on; <see langword="false"/> for soft off.</param>
        /// <returns><see langword="true"/> if the read-back confirmed the new state.</returns>
        public Task<bool> SetDeviceAsync(EdgeController device, bool on)
        {
            DevicePower? unit = Get(device);
            return unit is null ? Task.FromResult(false) : SetAsync(unit, on);
        }

        /// <summary>Reads how Windows rotates the picture on a unit's monitor now.</summary>
        /// <param name="unit">The unit.</param>
        /// <returns>The rotation, or <see cref="DisplayRotation.Unknown"/> if the monitor is not known.</returns>
        public DisplayRotation ReadRotation(DevicePower unit)
        {
            if (unit is null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            string? monitorName = unit.MonitorName;
            if (monitorName is null)
            {
                return DisplayRotation.Unknown;
            }

            foreach (MonitorInfo monitor in _ddc.GetActiveMonitors())
            {
                if (string.Equals(monitor.GdiName, monitorName, StringComparison.OrdinalIgnoreCase))
                {
                    return monitor.Rotation;
                }
            }

            return DisplayRotation.Unknown;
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
            _units.Clear();
        }

        private static bool IsOk(DdcStatus status)
        {
            return status == DdcStatus.Ok;
        }

        private static PowerState Interpret(uint value)
        {
            // A value outside the MCCS power modes means the state cannot be trusted.
            PowerState state = DdcRequests.ToPowerState(value);
            return state == PowerState.Unknown ? PowerState.Unavailable : state;
        }

        private static string Hex(uint value)
        {
            return "0x" + value.ToString("X2", CultureInfo.InvariantCulture);
        }

        private async Task ReadAsync(DevicePower unit)
        {
            // A read or change in progress already gives a fresh state.
            if (unit.Running is Task running && !running.IsCompleted)
            {
                await running.ConfigureAwait(true);
                return;
            }

            Task work = ReadCoreAsync(unit);
            unit.Running = work;
            try
            {
                await work.ConfigureAwait(true);
            }
            finally
            {
                if (ReferenceEquals(unit.Running, work))
                {
                    unit.Running = null;
                }
            }
        }

        private async Task<bool> SetAsync(DevicePower unit, bool on)
        {
            // Wait for a read in progress (for example after the window got the focus).
            while (unit.Running is Task running && !running.IsCompleted)
            {
                await running.ConfigureAwait(true);
            }

            if (_disposed || !IsTracked(unit) || !unit.CanChange)
            {
                return false;
            }

            Task<bool> work = ChangeCoreAsync(unit, on);
            unit.Running = work;
            try
            {
                return await work.ConfigureAwait(true);
            }
            finally
            {
                if (ReferenceEquals(unit.Running, work))
                {
                    unit.Running = null;
                }
            }
        }

        private async Task ReadCoreAsync(DevicePower unit)
        {
            DisplaySettings? levels = unit.Device.Settings;
            Probe probe = await Task.Run(() => ReadPower(levels)).ConfigureAwait(true);
            if (_disposed || !IsTracked(unit))
            {
                return;
            }

            probe.Replay(_diagnostics);
            Apply(unit, probe);
            if (probe.State == PowerState.On || probe.State == PowerState.Off)
            {
                unit.LastFailure = PowerFailure.None;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        private async Task<bool> ChangeCoreAsync(DevicePower unit, bool on)
        {
            unit.IsBusy = true;
            Changed?.Invoke(this, EventArgs.Empty);
            try
            {
                DisplaySettings? levels = unit.Device.Settings;
                Probe probe = await Task.Run(() => ChangePower(on, levels)).ConfigureAwait(true);
                if (_disposed || !IsTracked(unit))
                {
                    return false;
                }

                probe.Replay(_diagnostics);
                Apply(unit, probe);
                unit.LastFailure = probe.Failure;
                return probe.Failure == PowerFailure.None;
            }
            finally
            {
                unit.IsBusy = false;
                unit.IsCoolingDown = true;
                if (!_disposed)
                {
                    Changed?.Invoke(this, EventArgs.Empty);
                }

                EndCooldownLater(unit);
            }
        }

        /// <summary>
        /// Ends the cooldown after <see cref="EdgeProtocol.PowerChangeCooldown"/> (a one-shot wait, not polling) and
        /// reads the state again, so the screen shows the real state even if the confirmation timed out.
        /// </summary>
        private async void EndCooldownLater(DevicePower unit)
        {
            await Task.Delay(EdgeProtocol.PowerChangeCooldown).ConfigureAwait(true);
            if (_disposed || !IsTracked(unit))
            {
                return;
            }

            unit.IsCoolingDown = false;
            await ReadAsync(unit).ConfigureAwait(true);
            if (!_disposed)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Runs on a worker thread: finds the monitor and reads VCP 0xD6.
        /// </summary>
        private Probe ReadPower(DisplaySettings? levels)
        {
            var probe = new Probe();
            if (!Locate(probe, levels))
            {
                return probe;
            }

            DdcReading reading = ReadWithRetry(probe, probe.MonitorName!, EdgeProtocol.VcpPowerMode, null);
            if (reading.Status == DdcStatus.Ok)
            {
                probe.Value = reading.Value;
                probe.State = Interpret(reading.Value);
            }
            else
            {
                probe.State = PowerState.Unavailable;
            }

            return probe;
        }

        /// <summary>Runs on a worker thread: writes VCP 0xD6 (0x01 or 0x04), then reads it back.</summary>
        private Probe ChangePower(bool on, DisplaySettings? levels)
        {
            var probe = new Probe();
            if (!Locate(probe, levels))
            {
                probe.Failure = PowerFailure.Unavailable;
                return probe;
            }

            string monitor = probe.MonitorName!;
            byte target = on ? EdgeProtocol.PowerOn : EdgeProtocol.PowerSoftOff;
            PowerState expected = on ? PowerState.On : PowerState.Off;

            // First check here; the DDC layer checks again right before writing.
            DdcCheckResult check = DdcRequests.CheckWrite(EdgeProtocol.VcpPowerMode, target);
            if (check != DdcCheckResult.Allowed)
            {
                probe.Log(DiagnosticKind.RequestRejected, "VCP " + Hex(EdgeProtocol.VcpPowerMode) + " = " + Hex(target) + ": " + check);
                probe.Failure = PowerFailure.Rejected;
                return probe;
            }

            DdcStatus write = WriteWithRetry(probe, monitor, target);
            if (write == DdcStatus.Rejected)
            {
                probe.Failure = PowerFailure.Rejected;
                return probe;
            }

            DdcReading readBack = DdcReading.Failure(write);
            if (IsOk(write))
            {
                readBack = ReadUntilConfirmed(probe, monitor, expected);
            }

            bool answered = readBack.Status == DdcStatus.Ok;
            if (answered)
            {
                probe.Value = readBack.Value;
                probe.State = Interpret(readBack.Value);
            }
            else if (write == DdcStatus.MonitorNotFound || readBack.Status == DdcStatus.MonitorNotFound)
            {
                probe.State = PowerState.Unavailable;
            }

            if (!on && !answered && write != DdcStatus.MonitorNotFound)
            {
                // No DDC/CI answer after turning the screen off. Write "on" once, so the screen is not
                // left off in a state that software cannot confirm.
                DdcStatus restore = _ddc.Write(monitor, EdgeProtocol.VcpPowerMode, EdgeProtocol.PowerOn);
                probe.Log(IsOk(restore) ? DiagnosticKind.DdcWrite : DiagnosticKind.DdcFailed, monitor + " restore VCP " + Hex(EdgeProtocol.VcpPowerMode) + " = " + Hex(EdgeProtocol.PowerOn) + " " + restore);
            }

            if (answered && probe.State == expected)
            {
                probe.Failure = PowerFailure.None;
            }
            else
            {
                probe.Failure = (probe.State == PowerState.Unavailable || probe.State == PowerState.NoDisplay) && !answered ? PowerFailure.Unavailable : PowerFailure.NotConfirmed;
            }

            return probe;
        }

        /// <summary>Finds the unit's monitor among the active displays.</summary>
        private bool Locate(Probe probe, DisplaySettings? levels)
        {
            IReadOnlyList<MonitorInfo> monitors = _ddc.GetActiveMonitors();
            MonitorCandidates candidates = MonitorPairing.FindCandidates(monitors);
            if (candidates.Indices.Count == 0)
            {
                probe.Log(DiagnosticKind.DdcFailed, "no XENEON EDGE monitor among " + monitors.Count.ToString(CultureInfo.InvariantCulture) + " active monitors");
                probe.State = PowerState.NoDisplay;
                return false;
            }

            if (candidates.Indices.Count == 1)
            {
                return SetMonitor(probe, monitors[candidates.Indices[0]], candidates.Method);
            }

            // Several XENEON EDGE monitors: compare their VCP 0x10/0x12 with this unit's backlight and contrast.
            // Without a unique match, power control stays off.
            if (levels is null)
            {
                probe.State = PowerState.NotPaired;
                return false;
            }

            var readings = new List<MonitorLevels?>();
            foreach (int index in candidates.Indices)
            {
                string name = monitors[index].GdiName;
                DdcReading luminance = ReadWithRetry(probe, name, EdgeProtocol.VcpLuminance, null);
                DdcReading contrast = IsOk(luminance.Status) ? ReadWithRetry(probe, name, EdgeProtocol.VcpContrast, null) : luminance;
                readings.Add(IsOk(luminance.Status) && IsOk(contrast.Status) ? new MonitorLevels(luminance.Value, contrast.Value) : null);
            }

            int match = MonitorPairing.MatchByLevels(levels.Backlight, levels.Contrast, readings);
            if (match < 0)
            {
                probe.Log(DiagnosticKind.DdcFailed, "monitor of this unit not identified among " + candidates.Indices.Count.ToString(CultureInfo.InvariantCulture) + " XENEON EDGE monitors");
                probe.State = PowerState.NotPaired;
                return false;
            }

            return SetMonitor(probe, monitors[candidates.Indices[match]], PairingMethod.ValueMatch);
        }

        private static bool SetMonitor(Probe probe, MonitorInfo monitor, PairingMethod method)
        {
            if (string.IsNullOrEmpty(monitor.GdiName))
            {
                probe.State = PowerState.Unavailable;
                return false;
            }

            probe.MonitorName = monitor.GdiName;
            probe.MonitorDevicePath = monitor.DevicePath;
            probe.Method = method;
            return true;
        }

        /// <summary>Reads a VCP code, with up to <see cref="EdgeProtocol.DdcMaxAttempts"/> attempts.</summary>
        private DdcReading ReadWithRetry(Probe probe, string monitor, byte vcpCode, PowerState? expected)
        {
            DdcReading reading = DdcReading.Failure(DdcStatus.NoResponse);
            for (int attempt = 1; attempt <= EdgeProtocol.DdcMaxAttempts; attempt++)
            {
                if (attempt > 1)
                {
                    Thread.Sleep(EdgeProtocol.DdcRetryDelays[attempt - 2]);
                }

                reading = _ddc.Read(monitor, vcpCode);
                if (IsOk(reading.Status))
                {
                    probe.Log(DiagnosticKind.DdcRead, monitor + " VCP " + Hex(vcpCode) + " = " + Hex(reading.Value));
                    if (!expected.HasValue || DdcRequests.ToPowerState(reading.Value) == expected.Value)
                    {
                        return reading;
                    }
                }
                else
                {
                    probe.Log(DiagnosticKind.DdcFailed, monitor + " read VCP " + Hex(vcpCode) + " " + reading.Status + " (attempt " + attempt.ToString(CultureInfo.InvariantCulture) + ")");
                    if (reading.Status == DdcStatus.Rejected || reading.Status == DdcStatus.MonitorNotFound)
                    {
                        return reading;
                    }
                }
            }

            return reading;
        }

        /// <summary>
        /// Reads VCP 0xD6 back until it shows the expected state or <see cref="EdgeProtocol.PowerConfirmTimeout"/>
        /// has passed.
        /// </summary>
        private DdcReading ReadUntilConfirmed(Probe probe, string monitor, PowerState expected)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            Thread.Sleep(EdgeProtocol.PowerReadBackDelay);
            DdcReading reading;
            int attempt = 0;
            while (true)
            {
                attempt++;
                reading = _ddc.Read(monitor, EdgeProtocol.VcpPowerMode);
                if (IsOk(reading.Status))
                {
                    probe.Log(DiagnosticKind.DdcRead, monitor + " VCP " + Hex(EdgeProtocol.VcpPowerMode) + " = " + Hex(reading.Value) + " (read-back " + attempt.ToString(CultureInfo.InvariantCulture) + ", " + elapsed.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms)");
                    if (DdcRequests.ToPowerState(reading.Value) == expected)
                    {
                        return reading;
                    }
                }
                else
                {
                    probe.Log(DiagnosticKind.DdcFailed, monitor + " read-back " + attempt.ToString(CultureInfo.InvariantCulture) + " " + reading.Status + " (" + elapsed.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms)");
                    if (reading.Status == DdcStatus.Rejected || reading.Status == DdcStatus.MonitorNotFound)
                    {
                        return reading;
                    }
                }

                if (elapsed.Elapsed >= EdgeProtocol.PowerConfirmTimeout)
                {
                    return reading;
                }

                Thread.Sleep(EdgeProtocol.PowerConfirmInterval);
            }
        }

        private DdcStatus WriteWithRetry(Probe probe, string monitor, byte value)
        {
            DdcStatus status = DdcStatus.NoResponse;
            for (int attempt = 1; attempt <= EdgeProtocol.DdcMaxAttempts; attempt++)
            {
                if (attempt > 1)
                {
                    Thread.Sleep(EdgeProtocol.DdcRetryDelays[attempt - 2]);
                }

                status = _ddc.Write(monitor, EdgeProtocol.VcpPowerMode, value);
                if (IsOk(status))
                {
                    probe.Log(DiagnosticKind.DdcWrite, monitor + " VCP " + Hex(EdgeProtocol.VcpPowerMode) + " = " + Hex(value));
                    return status;
                }

                probe.Log(DiagnosticKind.DdcFailed, monitor + " write VCP " + Hex(EdgeProtocol.VcpPowerMode) + " = " + Hex(value) + " " + status + " (attempt " + attempt.ToString(CultureInfo.InvariantCulture) + ")");
                if (status == DdcStatus.Rejected || status == DdcStatus.MonitorNotFound)
                {
                    return status;
                }
            }

            return status;
        }

        private void Apply(DevicePower unit, Probe probe)
        {
            PowerState previous = unit.State;

            // A change whose read-back did not answer keeps the previous state, so the switch goes back.
            if (probe.State != PowerState.Unknown)
            {
                unit.State = probe.State;
            }

            if (probe.MonitorName is not null)
            {
                unit.MonitorName = probe.MonitorName;
                unit.MonitorDevicePath = probe.MonitorDevicePath;
                unit.MonitorMethod = probe.Method;
            }
            else if (probe.State == PowerState.Unavailable || probe.State == PowerState.NotPaired || probe.State == PowerState.NoDisplay)
            {
                unit.MonitorName = null;
                unit.MonitorDevicePath = null;
                unit.MonitorMethod = PairingMethod.None;
            }

            if (probe.Value.HasValue)
            {
                unit.LastValue = probe.Value;
                unit.LastReadTime = DateTime.Now;
            }

            unit.SinceLastRead.Restart();
            if (previous != unit.State)
            {
                _diagnostics.Record(DiagnosticKind.PowerChanged, unit.State.ToString());
            }
        }

        private bool IsTracked(DevicePower unit)
        {
            return _units.TryGetValue(unit.Device, out DevicePower? tracked) && ReferenceEquals(tracked, unit);
        }

        private void OnDevicesChanged(object? sender, EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            bool changed = false;
            IReadOnlyList<EdgeController> devices = _devices.Devices;

            // A unit that is no longer ready (or was released) loses its power state; it is read again
            // when it becomes ready (connect, reconnect).
            foreach (EdgeController device in new List<EdgeController>(_units.Keys))
            {
                if (device.State != DeviceState.Ready || !Contains(devices, device))
                {
                    _units.Remove(device);
                    changed = true;
                }
            }

            var added = new List<DevicePower>();
            foreach (EdgeController device in devices)
            {
                if (device.State == DeviceState.Ready && !_units.ContainsKey(device))
                {
                    var unit = new DevicePower(device);
                    _units.Add(device, unit);
                    added.Add(unit);
                    changed = true;
                }
            }

            if (changed)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }

            foreach (DevicePower unit in added)
            {
                StartRead(unit);
            }
        }

        private async void StartRead(DevicePower unit)
        {
            await ReadAsync(unit).ConfigureAwait(true);
        }

        private static bool Contains(IReadOnlyList<EdgeController> devices, EdgeController device)
        {
            foreach (EdgeController item in devices)
            {
                if (ReferenceEquals(item, device))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>What a worker-thread probe found.</summary>
        private sealed class Probe
        {
            private readonly List<KeyValuePair<DiagnosticKind, string>> _log = new List<KeyValuePair<DiagnosticKind, string>>();

            public PowerState State { get; set; } = PowerState.Unknown;

            public string? MonitorName { get; set; }

            public string? MonitorDevicePath { get; set; }

            public PairingMethod Method { get; set; }

            public uint? Value { get; set; }

            public PowerFailure Failure { get; set; }

            public void Log(DiagnosticKind kind, string detail)
            {
                _log.Add(new KeyValuePair<DiagnosticKind, string>(kind, detail));
            }

            public void Replay(IDiagnosticsSink sink)
            {
                foreach (KeyValuePair<DiagnosticKind, string> entry in _log)
                {
                    sink.Record(entry.Key, entry.Value);
                }
            }
        }
    }
}
