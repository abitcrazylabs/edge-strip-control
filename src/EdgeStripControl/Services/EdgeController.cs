using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Core.Scheduling;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// Result of writing display values to the device.
    /// </summary>
    internal enum WriteOutcome
    {
        /// <summary>All values were written and the read-back matches.</summary>
        Applied = 0,

        /// <summary>The device already held the values; nothing was sent.</summary>
        NoChange = 1,

        /// <summary>The values were written but the read-back differs from them.</summary>
        Mismatch = 2,

        /// <summary>The device is not ready (not connected, connecting, or in error).</summary>
        NotReady = 3,

        /// <summary>A request failed the allow-list or deny-list check and was not sent.</summary>
        Rejected = 4,

        /// <summary>The read-back did not answer; the device state is unknown.</summary>
        ReadBackFailed = 5,

        /// <summary>The device was removed during the write.</summary>
        Disconnected = 6,
    }

    /// <summary>
    /// The connection to one XENEON EDGE: its state machine and its serialized request queue (one queue per unit).
    /// </summary>
    internal sealed class EdgeController : IDisposable
    {
        private readonly IEdgeControlChannelOpener _opener;
        private readonly IDiagnosticsSink _diagnostics;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly Stopwatch _sinceLastCommand = new Stopwatch();

        private IEdgeControlChannel? _channel;
        private int _generation;
        private bool _valuesUncertain;
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="EdgeController"/> class.</summary>
        /// <param name="channel">The control channel found by discovery.</param>
        /// <param name="deviceId">The device ID (hash of the serial number).</param>
        /// <param name="number">The device number (#1, #2…).</param>
        /// <param name="opener">Opens the control channel.</param>
        /// <param name="diagnostics">Receives diagnostic events.</param>
        public EdgeController(ControlChannelInfo channel, string deviceId, int number, IEdgeControlChannelOpener opener, IDiagnosticsSink diagnostics)
        {
            Channel = channel ?? throw new ArgumentNullException(nameof(channel));
            DeviceId = deviceId ?? throw new ArgumentNullException(nameof(deviceId));
            Number = number;
            _opener = opener ?? throw new ArgumentNullException(nameof(opener));
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
        }

        /// <summary>
        /// Raised on the UI thread when the state or the values changed.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>Gets the control channel found by discovery (memory only).</summary>
        public ControlChannelInfo Channel { get; }

        /// <summary>Gets the device ID (hash of the serial number; never the serial number itself).</summary>
        public string DeviceId { get; }

        /// <summary>Gets the device number (#1, #2…).</summary>
        public int Number { get; }

        /// <summary>Gets the connection state.</summary>
        public DeviceState State { get; private set; } = DeviceState.Connecting;

        /// <summary>Gets the error reason when <see cref="State"/> is <see cref="DeviceState.Error"/>.</summary>
        public DeviceError Error { get; private set; }

        /// <summary>Gets the values last read from the device, or <see langword="null"/>.</summary>
        public DisplaySettings? Settings { get; private set; }

        /// <summary>Gets a value indicating whether <see cref="Settings"/> was confirmed.</summary>
        public bool SettingsConfirmed { get; private set; }

        /// <summary>Gets the firmware version text, or <see langword="null"/> if it could not be read.</summary>
        public string? FirmwareVersion { get; private set; }

        /// <summary>Gets the local time of the last successful read, or <see langword="null"/>.</summary>
        public DateTime? LastReadTime { get; private set; }

        /// <summary>
        /// Opens the control channel and reads the values.
        /// </summary>
        /// <returns>A task that completes when the device is ready or has failed.</returns>
        public async Task ConnectAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (_disposed)
                {
                    return;
                }

                CloseChannel();
                ClearValues();
                SetState(DeviceState.Connecting, DeviceError.None);

                IEdgeControlChannel? channel = _opener.TryOpen(Channel.DevicePath);
                if (channel is null)
                {
                    SetState(DeviceState.Error, DeviceError.OpenFailed);
                    return;
                }

                _channel = channel;
                await ReadAllAsync(_generation).ConfigureAwait(true);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Reads the values again (only when the user asks).</summary>
        /// <returns>A task that completes when the read is done.</returns>
        public async Task RefreshAsync()
        {
            if (State != DeviceState.Ready || _channel is null)
            {
                await ConnectAsync().ConfigureAwait(true);
                return;
            }

            await _gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (!_disposed && _channel is not null)
                {
                    await ReadAllAsync(_generation).ConfigureAwait(true);
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// Writes the values that differ from the device's current values, one request at a time, then reads all
        /// values back once.
        /// </summary>
        /// <param name="target">The values to write.</param>
        /// <returns>The outcome.</returns>
        public async Task<WriteOutcome> WriteAsync(DisplaySettings target)
        {
            if (target is null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            await _gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (_disposed || _channel is null || State != DeviceState.Ready || Settings is null)
                {
                    return WriteOutcome.NotReady;
                }

                int generation = _generation;

                // After a failed read-back the device values are unknown, so every value is written again.
                IReadOnlyList<DisplaySetting> changed = _valuesUncertain
                    ? DisplaySettings.AllSettings
                    : DisplaySettingsDiff.Changed(Settings, target);
                if (changed.Count == 0)
                {
                    return WriteOutcome.NoChange;
                }

                foreach (DisplaySetting setting in changed)
                {
                    WriteOutcome? failure = await WriteOneAsync(setting, target.Get(setting), generation).ConfigureAwait(true);
                    if (failure.HasValue)
                    {
                        return failure.Value;
                    }
                }

                await Task.Delay(EdgeProtocol.ReadBackDelay).ConfigureAwait(true);
                if (generation != _generation)
                {
                    return WriteOutcome.Disconnected;
                }

                ReadOutcome reading = await ReadAsync(EdgeReadRequest.DisplaySettings, generation).ConfigureAwait(true);
                if (generation != _generation)
                {
                    return WriteOutcome.Disconnected;
                }

                switch (reading.Status)
                {
                    case ExchangeStatus.Ok:
                        Settings = reading.Settings;
                        SettingsConfirmed = true;
                        LastReadTime = DateTime.Now;
                        _valuesUncertain = false;
                        Changed?.Invoke(this, EventArgs.Empty);
                        return target.Equals(Settings) ? WriteOutcome.Applied : WriteOutcome.Mismatch;
                    case ExchangeStatus.IoError:
                    case ExchangeStatus.Closed:
                        HandleDisconnect();
                        return WriteOutcome.Disconnected;
                    default:
                        _valuesUncertain = true;
                        return WriteOutcome.ReadBackFailed;
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Returns whether this controller uses the given device interface path.</summary>
        /// <param name="devicePath">The device interface path from a removal notice.</param>
        /// <returns><see langword="true"/> if the paths match.</returns>
        public bool UsesPath(string devicePath)
        {
            return string.Equals(devicePath, Channel.DevicePath, StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CloseChannel();
        }

        private async Task<WriteOutcome?> WriteOneAsync(DisplaySetting setting, byte value, int generation)
        {
            byte[] report = HidRequests.EncodeWrite(setting, value);

            // First check here; the channel checks again right before writing.
            RequestCheckResult check = HidRequests.Check(report);
            if (check != RequestCheckResult.Allowed)
            {
                _diagnostics.Record(DiagnosticKind.RequestRejected, check.ToString());
                return WriteOutcome.Rejected;
            }

            await WaitForSpacingAsync().ConfigureAwait(true);
            IEdgeControlChannel? channel = _channel;
            if (channel is null || generation != _generation)
            {
                return WriteOutcome.Disconnected;
            }

            // The confirmation is optional: a timeout is not a failure.
            ExchangeResult result = await channel.ExchangeAsync(report, EdgeProtocol.CommandWriteSetting, EdgeProtocol.WriteConfirmTimeout).ConfigureAwait(true);
            _sinceLastCommand.Restart();
            _valuesUncertain = true;
            switch (result.Status)
            {
                case ExchangeStatus.Ok:
                case ExchangeStatus.Timeout:
                    return null;
                case ExchangeStatus.Rejected:
                    return WriteOutcome.Rejected;
                default:
                    HandleDisconnect();
                    return WriteOutcome.Disconnected;
            }
        }

        private async Task ReadAllAsync(int generation)
        {
            ReadOutcome reading = await ReadAsync(EdgeReadRequest.DisplaySettings, generation).ConfigureAwait(true);
            if (generation != _generation)
            {
                return;
            }

            if (reading.Status == ExchangeStatus.Ok && reading.Settings is not null && HidResponses.IsSuspicious(reading.Settings))
            {
                reading = await ConfirmSuspiciousAsync(reading, generation).ConfigureAwait(true);
                if (generation != _generation)
                {
                    return;
                }
            }

            switch (reading.Status)
            {
                case ExchangeStatus.Ok:
                    break;
                case ExchangeStatus.IoError:
                case ExchangeStatus.Closed:
                    HandleDisconnect();
                    return;
                case ExchangeStatus.Rejected:
                    CloseChannel();
                    SetState(DeviceState.Error, DeviceError.RequestRejected);
                    return;
                default:
                    CloseChannel();
                    SetState(DeviceState.Error, reading.InvalidResponse ? DeviceError.InvalidResponse : DeviceError.NoResponse);
                    return;
            }

            // The firmware version is information only (single source); failing to read it is not fatal.
            ReadOutcome firmware = await ReadAsync(EdgeReadRequest.FirmwareVersion, generation).ConfigureAwait(true);
            if (generation != _generation)
            {
                return;
            }

            if (firmware.Status == ExchangeStatus.IoError || firmware.Status == ExchangeStatus.Closed)
            {
                HandleDisconnect();
                return;
            }

            Settings = reading.Settings;
            SettingsConfirmed = reading.Confirmed;
            FirmwareVersion = firmware.FirmwareVersion ?? FirmwareVersion;
            LastReadTime = DateTime.Now;
            _valuesUncertain = false;
            SetState(DeviceState.Ready, DeviceError.None);
        }

        private async Task<ReadOutcome> ConfirmSuspiciousAsync(ReadOutcome first, int generation)
        {
            ReadOutcome previous = first;
            for (int i = 0; i < EdgeProtocol.MaxSuspiciousRereads; i++)
            {
                _diagnostics.Record(DiagnosticKind.SuspiciousReading, previous.Settings?.ToString());
                ReadOutcome next = await ReadAsync(EdgeReadRequest.DisplaySettings, generation).ConfigureAwait(true);
                if (generation != _generation || next.Status != ExchangeStatus.Ok)
                {
                    return next;
                }

                // Two equal readings in a row are accepted, as are readings that no longer look suspicious.
                if (next.Settings!.Equals(previous.Settings) || !HidResponses.IsSuspicious(next.Settings))
                {
                    return next;
                }

                previous = next;
            }

            return ReadOutcome.Unconfirmed(previous.Settings!);
        }

        private async Task<ReadOutcome> ReadAsync(EdgeReadRequest request, int generation)
        {
            byte[] report = HidRequests.EncodeRead(request);
            byte command = HidRequests.GetCommand(request);
            bool sawInvalid = false;

            // First check here; the channel checks again right before writing.
            RequestCheckResult check = HidRequests.Check(report);
            if (check != RequestCheckResult.Allowed)
            {
                _diagnostics.Record(DiagnosticKind.RequestRejected, check.ToString());
                return ReadOutcome.Failed(ExchangeStatus.Rejected, false);
            }

            for (int attempt = 1; attempt <= EdgeProtocol.MaxReadAttempts; attempt++)
            {
                if (attempt > 1)
                {
                    await Task.Delay(EdgeProtocol.ReadRetryDelays[attempt - 2]).ConfigureAwait(true);
                }

                await WaitForSpacingAsync().ConfigureAwait(true);
                IEdgeControlChannel? channel = _channel;
                if (channel is null || generation != _generation)
                {
                    return ReadOutcome.Failed(ExchangeStatus.Closed, sawInvalid);
                }

                ExchangeResult result = await channel.ExchangeAsync(report, command, EdgeProtocol.ReadTimeout).ConfigureAwait(true);
                _sinceLastCommand.Restart();
                switch (result.Status)
                {
                    case ExchangeStatus.Ok:
                        ReadOutcome? parsed = Parse(request, result.Response!);
                        if (parsed is not null)
                        {
                            return parsed;
                        }

                        sawInvalid = true;
                        break;
                    case ExchangeStatus.Timeout:
                        _diagnostics.Record(DiagnosticKind.ReadTimeout, attempt.ToString(CultureInfo.InvariantCulture));
                        break;
                    default:
                        return ReadOutcome.Failed(result.Status, sawInvalid);
                }
            }

            return ReadOutcome.Failed(ExchangeStatus.Timeout, sawInvalid);
        }

        private ReadOutcome? Parse(EdgeReadRequest request, byte[] response)
        {
            if (request == EdgeReadRequest.FirmwareVersion)
            {
                ResponseParseResult result = HidResponses.ParseFirmwareVersion(response, out string? version);
                if (result == ResponseParseResult.Ok)
                {
                    return ReadOutcome.Firmware(version!);
                }

                _diagnostics.Record(DiagnosticKind.InvalidResponse, result.ToString());
                return null;
            }

            ResponseParseResult settingsResult = HidResponses.ParseDisplaySettings(response, out DisplaySettings? settings);
            if (settingsResult == ResponseParseResult.Ok)
            {
                return ReadOutcome.Reading(settings!);
            }

            _diagnostics.Record(DiagnosticKind.InvalidResponse, settingsResult.ToString());
            return null;
        }

        private async Task WaitForSpacingAsync()
        {
            if (!_sinceLastCommand.IsRunning)
            {
                return;
            }

            TimeSpan wait = EdgeProtocol.MinCommandSpacing - _sinceLastCommand.Elapsed;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait).ConfigureAwait(true);
            }
        }

        private void HandleDisconnect()
        {
            CloseChannel();
            ClearValues();
            SetState(DeviceState.Disconnected, DeviceError.None);
        }

        private void CloseChannel()
        {
            // Changing the generation makes any request still in progress discard its result.
            _generation++;
            _channel?.Dispose();
            _channel = null;
            _sinceLastCommand.Reset();
        }

        private void ClearValues()
        {
            Settings = null;
            SettingsConfirmed = false;
            _valuesUncertain = false;
        }

        private void SetState(DeviceState state, DeviceError error)
        {
            bool stateChanged = State != state || Error != error;
            State = state;
            Error = error;
            if (stateChanged)
            {
                _diagnostics.Record(DiagnosticKind.StateChanged, error == DeviceError.None ? state.ToString() : state + "/" + error);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Result of one read request, after retries.
        /// </summary>
        private sealed class ReadOutcome
        {
            private ReadOutcome(ExchangeStatus status, DisplaySettings? settings, string? firmwareVersion, bool confirmed, bool invalidResponse)
            {
                Status = status;
                Settings = settings;
                FirmwareVersion = firmwareVersion;
                Confirmed = confirmed;
                InvalidResponse = invalidResponse;
            }

            public ExchangeStatus Status { get; }

            public DisplaySettings? Settings { get; }

            public string? FirmwareVersion { get; }

            public bool Confirmed { get; }

            public bool InvalidResponse { get; }

            public static ReadOutcome Reading(DisplaySettings settings)
            {
                return new ReadOutcome(ExchangeStatus.Ok, settings, null, confirmed: true, invalidResponse: false);
            }

            public static ReadOutcome Unconfirmed(DisplaySettings settings)
            {
                return new ReadOutcome(ExchangeStatus.Ok, settings, null, confirmed: false, invalidResponse: false);
            }

            public static ReadOutcome Firmware(string version)
            {
                return new ReadOutcome(ExchangeStatus.Ok, null, version, confirmed: true, invalidResponse: false);
            }

            public static ReadOutcome Failed(ExchangeStatus status, bool invalidResponse)
            {
                return new ReadOutcome(status, null, null, confirmed: false, invalidResponse);
            }
        }
    }
}
