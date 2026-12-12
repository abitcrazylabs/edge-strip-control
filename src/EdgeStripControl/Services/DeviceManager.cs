using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// Finds XENEON EDGE units, identifies each by a hash of its serial number, assigns the numbers #1, #2…, and owns
    /// one <see cref="EdgeController"/> (with its own request queue) per unit.
    /// </summary>
    internal sealed class DeviceManager : IDisposable
    {
        /// <summary>Whether more than one unit may be controlled.</summary>
        internal static readonly bool MultiDeviceEnabled = false;

        /// <summary>Wait after a device arrival before opening it, so that Windows finishes setting it up.</summary>
        private static readonly TimeSpan ArrivalSettleDelay = TimeSpan.FromSeconds(1);

        private readonly IEdgeDeviceLocator _locator;
        private readonly IEdgeControlChannelOpener _opener;
        private readonly ISystemEvents _systemEvents;
        private readonly SettingsService _settings;
        private readonly SettingsSync _sync;
        private readonly IDiagnosticsSink _diagnostics;
        private readonly IIcueDetector _icue;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly List<EdgeController> _devices = new List<EdgeController>();

        private DeviceState _state = DeviceState.NotFound;
        private DeviceError _error;
        private int _rescanRequest;
        private int _relatedRequest;
        private bool _pairedTouchEvent;
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="DeviceManager"/> class.</summary>
        /// <param name="locator">Finds the devices.</param>
        /// <param name="opener">Opens control channels.</param>
        /// <param name="systemEvents">Device arrival and removal notifications.</param>
        /// <param name="settings">The settings (device key and device records).</param>
        /// <param name="sync">Records the values of a device when it connects.</param>
        /// <param name="diagnostics">Receives diagnostic events.</param>
        /// <param name="icue">Checks whether iCUE is running, after device access failed.</param>
        public DeviceManager(
            IEdgeDeviceLocator locator,
            IEdgeControlChannelOpener opener,
            ISystemEvents systemEvents,
            SettingsService settings,
            SettingsSync sync,
            IDiagnosticsSink diagnostics,
            IIcueDetector icue)
        {
            _locator = locator ?? throw new ArgumentNullException(nameof(locator));
            _opener = opener ?? throw new ArgumentNullException(nameof(opener));
            _systemEvents = systemEvents ?? throw new ArgumentNullException(nameof(systemEvents));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sync = sync ?? throw new ArgumentNullException(nameof(sync));
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
            _icue = icue ?? throw new ArgumentNullException(nameof(icue));
            _systemEvents.HidInterfaceChanged += OnHidInterfaceChanged;
        }

        /// <summary>
        /// Raised on the UI thread when the devices, their states, or their values changed.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Raised on the UI thread after another HID device arrived or was removed and the touch screens were looked
        /// up again, when the paired touch screen of a unit may have a new handle (it changed, appeared, or was
        /// removed): touch input must be registered again.
        /// </summary>
        public event EventHandler? TouchScreensChanged;

        /// <summary>Gets the controlled devices, ordered by number.</summary>
        public IReadOnlyList<EdgeController> Devices => _devices.AsReadOnly();

        /// <summary>Gets the device shown in the main window (#1), or <see langword="null"/>.</summary>
        public EdgeController? Current => _devices.Count > 0 ? _devices[0] : null;

        /// <summary>Gets the overall state: the state of <see cref="Current"/>, or the discovery state.</summary>
        public DeviceState State => Current?.State ?? _state;

        /// <summary>
        /// Gets the overall error reason when <see cref="State"/> is <see cref="DeviceState.Error"/>.
        /// </summary>
        public DeviceError Error => Current?.Error ?? _error;

        /// <summary>
        /// Gets the number of connected units that are not controlled because multi-device support is turned off
        /// (<see cref="MultiDeviceEnabled"/>).
        /// </summary>
        public int UncontrolledCount { get; private set; }

        /// <summary>Gets the last discovery result, or <see langword="null"/> before the first search.</summary>
        public DiscoveryResult? Discovery { get; private set; }

        /// <summary>
        /// Gets a value indicating whether device access failed while iCUE was running, so iCUE may be
        /// the cause. iCUE is only checked after a failure; while everything works it is ignored.
        /// </summary>
        public bool IcueSuspected { get; private set; }

        /// <summary>Checks for iCUE after a failed read or write and updates <see cref="IcueSuspected"/>.</summary>
        public void CheckIcueAfterFailure()
        {
            SetIcueSuspected(_icue.IsRunning());
        }

        /// <summary>
        /// Looks for devices and connects to them.
        /// </summary>
        /// <returns>A task that completes when every device is ready or has failed.</returns>
        public Task StartAsync()
        {
            return ScanAsync();
        }

        /// <summary>
        /// Searches again and reconnects (the user pressed Retry).
        /// </summary>
        /// <returns>A task that completes when the search is done.</returns>
        public Task RescanAsync()
        {
            return ScanAsync();
        }

        /// <summary>
        /// Reads the values of the current device again, or searches again if no device is ready.
        /// </summary>
        /// <returns>A task that completes when the read is done.</returns>
        public Task RefreshAsync()
        {
            EdgeController? current = Current;
            return current is not null && current.State == DeviceState.Ready ? current.RefreshAsync() : ScanAsync();
        }

        /// <summary>Reads the values again after the computer woke up.</summary>
        /// <returns>A task that completes when the read or the search is done.</returns>
        public async Task ResumeRefreshAsync()
        {
            if (_disposed)
            {
                return;
            }

            EdgeController? current = Current;
            if (current is null && State != DeviceState.Error)
            {
                return;
            }

            if (current is not null && current.State == DeviceState.Ready)
            {
                await current.RefreshAsync().ConfigureAwait(true);
                if (_disposed || (ReferenceEquals(Current, current) && current.State == DeviceState.Ready))
                {
                    return;
                }
            }

            // The device was lost while the computer slept (for example USB power saving) or is in error: search again.
            await ScanAsync().ConfigureAwait(true);
        }

        /// <summary>
        /// Looks for the touch screens and monitors again without reconnecting the controlled units: updates
        /// <see cref="Discovery"/> and the touch screen paired with each unit.
        /// </summary>
        /// <returns><see langword="true"/> if the paired touch screen of a controlled unit changed.</returns>
        public async Task<bool> RefreshRelatedAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (_disposed || _devices.Count == 0)
                {
                    return false;
                }

                DiscoveryResult discovery = await Task.Run(() => _locator.Locate()).ConfigureAwait(true);
                if (_disposed)
                {
                    return false;
                }

                Discovery = discovery;
                bool touchChanged = false;
                foreach (EdgeController device in _devices)
                {
                    foreach (ControlChannelInfo channel in discovery.ControlChannels)
                    {
                        if (device.UsesPath(channel.DevicePath))
                        {
                            touchChanged |= !string.Equals(device.Channel.Touch.DevicePath, channel.Touch.DevicePath, StringComparison.OrdinalIgnoreCase);
                            device.Channel.UpdateTouch(channel.Touch);
                            break;
                        }
                    }
                }

                _diagnostics.Record(DiagnosticKind.DiscoveryCompleted, "touch screens and monitors looked up again: " + Summarize(discovery));
                Changed?.Invoke(this, EventArgs.Empty);
                return touchChanged;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _relatedRequest++;
            _systemEvents.HidInterfaceChanged -= OnHidInterfaceChanged;
            DisposeDevices();
        }

        private async Task ScanAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (_disposed)
                {
                    return;
                }

                DisposeDevices();
                UncontrolledCount = 0;
                SetState(DeviceState.Connecting, DeviceError.None);

                DiscoveryResult discovery = await Task.Run(() => _locator.Locate()).ConfigureAwait(true);
                if (_disposed)
                {
                    return;
                }

                Discovery = discovery;
                _diagnostics.Record(DiagnosticKind.DiscoveryCompleted, Summarize(discovery));

                if (discovery.ControlChannels.Count == 0)
                {
                    SetState(DeviceState.NotFound, DeviceError.None);
                    return;
                }

                // Every unit gets (and keeps) its number, also the ones that are not controlled.
                var found = new List<KeyValuePair<ControlChannelInfo, DeviceRecord>>();
                foreach (ControlChannelInfo channel in discovery.ControlChannels)
                {
                    string id = _settings.ComputeDeviceId(channel.IdentitySource);
                    found.Add(new KeyValuePair<ControlChannelInfo, DeviceRecord>(channel, _settings.GetOrAddDevice(id)));
                }

                found.Sort((a, b) => a.Value.Number.CompareTo(b.Value.Number));

                // Until multi-device support is verified, only the first unit (#1, the lowest number) is controlled.
                int controlled = MultiDeviceEnabled ? found.Count : 1;
                UncontrolledCount = found.Count - controlled;
                for (int i = 0; i < controlled; i++)
                {
                    var device = new EdgeController(found[i].Key, found[i].Value.Id, found[i].Value.Number, _opener, _diagnostics);
                    device.Changed += OnDeviceChanged;
                    _devices.Add(device);
                }
                Changed?.Invoke(this, EventArgs.Empty);

                foreach (EdgeController device in _devices.ToArray())
                {
                    await device.ConnectAsync().ConfigureAwait(true);
                    if (!_disposed && _devices.Contains(device) && device.State == DeviceState.Ready)
                    {
                        _sync.OnConnected(device);
                    }
                }
            }
            finally
            {
                UpdateIcueSuspicion();
                _gate.Release();
            }
        }

        private async void OnHidInterfaceChanged(object? sender, DeviceInterfaceEventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            if (!DevicePaths.HasSupportedVidPid(e.DevicePath))
            {
                await OnOtherHidInterfaceChangedAsync(e).ConfigureAwait(true);
                return;
            }

            _diagnostics.Record(e.Arrived ? DiagnosticKind.DeviceArrived : DiagnosticKind.DeviceRemoved, DevicePaths.Mask(e.DevicePath));

            if (!e.Arrived)
            {
                EdgeController? removed = null;
                foreach (EdgeController device in _devices)
                {
                    if (device.UsesPath(e.DevicePath))
                    {
                        removed = device;
                    }
                }

                if (removed is not null)
                {
                    // Released without its own state change, so the removal is recorded once (below).
                    removed.Changed -= OnDeviceChanged;
                    _devices.Remove(removed);
                    removed.Dispose();
                    if (_devices.Count == 0 && UncontrolledCount == 0)
                    {
                        SetState(DeviceState.Disconnected, DeviceError.None);
                        UpdateIcueSuspicion();
                        return;
                    }

                    // Another connected unit takes over: search again (below).
                }
                else if (State != DeviceState.Error && UncontrolledCount == 0)
                {
                    // Not one of ours, and nothing to recover from or to count again.
                    return;
                }
            }

            // Coalesce bursts of notifications into one search after the settle delay.
            int request = ++_rescanRequest;
            await Task.Delay(ArrivalSettleDelay).ConfigureAwait(true);
            if (request == _rescanRequest && !_disposed)
            {
                await ScanAsync().ConfigureAwait(true);
            }
        }

        /// <summary>Another HID device (not a control channel) arrived or was removed.</summary>
        private async Task OnOtherHidInterfaceChangedAsync(DeviceInterfaceEventArgs e)
        {
            if (_devices.Count == 0)
            {
                return;
            }

            foreach (EdgeController device in _devices)
            {
                _pairedTouchEvent |= string.Equals(device.Channel.Touch.DevicePath, e.DevicePath, StringComparison.OrdinalIgnoreCase);
            }

            int request = ++_relatedRequest;
            await Task.Delay(ArrivalSettleDelay).ConfigureAwait(true);
            if (request != _relatedRequest || _disposed)
            {
                return;
            }

            int touchScreensBefore = Discovery?.TouchScreensFound ?? -1;
            bool touchChanged = await RefreshRelatedAsync().ConfigureAwait(true);
            bool pairedTouchEvent = _pairedTouchEvent;
            _pairedTouchEvent = false;
            if (_disposed)
            {
                return;
            }

            // The handle of the paired touch screen may have changed (same path, new device): register touch input again.
            if (touchChanged || pairedTouchEvent || (Discovery?.TouchScreensFound ?? -1) != touchScreensBefore)
            {
                TouchScreensChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void OnDeviceChanged(object? sender, EventArgs e)
        {
            if (State == DeviceState.Ready)
            {
                SetIcueSuspected(false);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// After a search: when the device was not found or cannot be used, check whether iCUE is
        /// running; when it works, clear the suspicion.
        /// </summary>
        private void UpdateIcueSuspicion()
        {
            if (_disposed)
            {
                return;
            }

            DeviceState state = State;
            bool failed = state == DeviceState.NotFound
                || state == DeviceState.Disconnected
                || (state == DeviceState.Error && Error != DeviceError.MultipleDevices);
            SetIcueSuspected(failed && _icue.IsRunning());
        }

        private void SetIcueSuspected(bool value)
        {
            if (IcueSuspected != value)
            {
                IcueSuspected = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        private void DisposeDevices()
        {
            foreach (EdgeController device in _devices)
            {
                device.Changed -= OnDeviceChanged;
                device.Dispose();
            }

            _devices.Clear();
        }

        private void SetState(DeviceState state, DeviceError error)
        {
            bool stateChanged = _state != state || _error != error;
            _state = state;
            _error = error;
            if (stateChanged)
            {
                _diagnostics.Record(DiagnosticKind.StateChanged, error == DeviceError.None ? state.ToString() : state + "/" + error);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        private static string Summarize(DiscoveryResult discovery)
        {
            // One touch pairing method per control channel, in discovery order.
            var touch = new StringBuilder();
            foreach (ControlChannelInfo channel in discovery.ControlChannels)
            {
                touch.Append(touch.Length > 0 ? "/" : string.Empty).Append(channel.Touch.Method);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "channels={0} rejected={1} touchScreens={2} touch={3} monitors={4} monitor={5}",
                discovery.ControlChannels.Count,
                discovery.RejectedCandidates,
                discovery.TouchScreensFound,
                touch.Length > 0 ? touch.ToString() : PairingMethod.None.ToString(),
                discovery.Monitors.Count,
                discovery.MonitorMethod);
        }
    }
}
