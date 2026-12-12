using System;
using System.Globalization;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Gestures;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Pairing;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// Why touch input is or is not being received.
    /// </summary>
    internal enum TouchListenState
    {
        /// <summary>The swipe gesture is turned off; no touch input is registered.</summary>
        GestureOff = 0,

        /// <summary>No controlled unit has a paired touch screen.</summary>
        NoTouchScreen = 1,

        /// <summary>Touch input of the paired touch screen is being received.</summary>
        Listening = 2,

        /// <summary>Windows refused the Raw Input registration.</summary>
        RegistrationFailed = 3,
    }

    /// <summary>
    /// Connects the touch screen of the controlled unit to the gesture recognizer, turns the touched unit's screen
    /// off when the configured swipe is recognized, and checks the Windows touch mapping.
    /// </summary>
    internal sealed class GestureService : IDisposable
    {
        private readonly ITouchSource _source;
        private readonly ITouchGestureSettings _windowsGestures;
        private readonly ITouchMappingQuery _touchMapping;
        private readonly ITouchMappingLauncher _touchMappingTool;
        private readonly DeviceManager _devices;
        private readonly PowerService _power;
        private readonly SettingsService _settings;
        private readonly IDiagnosticsSink _diagnostics;
        private readonly GestureRecognizer _recognizer = new GestureRecognizer();
        private string? _activePath;
        private string? _failedPath;
        private string? _checkedTouchPath;
        private string? _checkedMonitorPath;
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="GestureService"/> class.</summary>
        /// <param name="source">Receives touch reports (owned and disposed by this service).</param>
        /// <param name="windowsGestures">Reads the Windows three- and four-finger gesture switch.</param>
        /// <param name="touchMapping">Reads the Windows touch mapping records (read-only).</param>
        /// <param name="touchMappingTool">Opens the Windows touch mapping tool.</param>
        /// <param name="devices">The device manager (the controlled unit and its touch screen).</param>
        /// <param name="power">Turns the touched unit's screen off; knows the unit's monitor.</param>
        /// <param name="settings">The settings (the gesture setting).</param>
        /// <param name="diagnostics">Receives diagnostic events.</param>
        public GestureService(
            ITouchSource source,
            ITouchGestureSettings windowsGestures,
            ITouchMappingQuery touchMapping,
            ITouchMappingLauncher touchMappingTool,
            DeviceManager devices,
            PowerService power,
            SettingsService settings,
            IDiagnosticsSink diagnostics)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _windowsGestures = windowsGestures ?? throw new ArgumentNullException(nameof(windowsGestures));
            _touchMapping = touchMapping ?? throw new ArgumentNullException(nameof(touchMapping));
            _touchMappingTool = touchMappingTool ?? throw new ArgumentNullException(nameof(touchMappingTool));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
            _source.ReportReceived += OnReportReceived;
            _devices.Changed += OnInputsChanged;
            _devices.TouchScreensChanged += OnTouchScreensChanged;
            _settings.Changed += OnInputsChanged;
            _power.Changed += OnPowerChanged;
            Reconcile();
        }

        /// <summary>
        /// Raised on the UI thread when the touch mapping state changed (the main window shows or hides its notice).
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Raised on the UI thread when turning a screen off by gesture failed (shown as a notification when the
        /// main window is closed; the open window shows the failure itself).
        /// </summary>
        public event EventHandler? ScreenOffFailed;

        /// <summary>Gets the touch input source (read-only use: its counters, for diagnostics).</summary>
        public ITouchSource Touch => _source;

        /// <summary>Gets why touch input is or is not being received.</summary>
        public TouchListenState ListenState { get; private set; }

        /// <summary>Gets the last finished touch sequence, or <see langword="null"/>.</summary>
        public GestureResult? LastGesture { get; private set; }

        /// <summary>Gets the picture rotation used for the last matching swipe, or <see langword="null"/>.</summary>
        public DisplayRotation? LastRotation { get; private set; }

        /// <summary>
        /// Gets what the last matching swipe did, in English for diagnostics, or <see langword="null"/>.
        /// </summary>
        public string? LastAction { get; private set; }

        /// <summary>Gets whether Windows maps the controlled unit's touch screen to its monitor.</summary>
        public TouchMappingState TouchMapping { get; private set; }

        /// <summary>Reads the Windows touch mapping again and updates <see cref="TouchMapping"/>.</summary>
        public void CheckTouchMapping()
        {
            if (_disposed)
            {
                return;
            }

            string? touchPath = _devices.Current?.Channel.Touch.DevicePath;
            string? monitorPath = _power.Current?.MonitorDevicePath;
            _checkedTouchPath = touchPath;
            _checkedMonitorPath = monitorPath;
            TouchMappingState state = touchPath is null || monitorPath is null
                ? TouchMappingState.Unknown
                : TouchMappingCheck.Decide(_touchMapping.ReadRecords(), touchPath, monitorPath);
            if (state == TouchMapping)
            {
                return;
            }

            TouchMapping = state;
            _diagnostics.Record(DiagnosticKind.TouchInput, "touch mapping " + state);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Registers touch input again after the computer woke up or after the touch screens changed: stops
        /// listening, forgets the touch devices seen so far (their handles may have changed), and starts again for
        /// the paired touch screen.
        /// </summary>
        /// <param name="reason">Why touch input is registered again, in English for diagnostics (for example "wake-up").</param>
        public void RestartTouch(string reason)
        {
            if (_disposed)
            {
                return;
            }

            if (_activePath is not null)
            {
                _source.Stop();
                _recognizer.Reset();
                _activePath = null;
                _diagnostics.Record(DiagnosticKind.TouchInput, "stopped (" + reason + ")");
            }

            _failedPath = null;
            Reconcile();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Opens the Windows touch mapping tool.</summary>
        /// <returns><see langword="true"/> if the tool started; <see langword="false"/> if it is missing or could not start.</returns>
        public bool OpenTouchMappingTool()
        {
            bool started = _touchMappingTool.Open();
            _diagnostics.Record(DiagnosticKind.TouchInput, started ? "touch mapping tool opened" : "touch mapping tool not available");
            return started;
        }

        /// <summary>
        /// Reads the Windows 11 "Three- and four-finger touch gestures" switch (HKCU, read-only).
        /// </summary>
        /// <returns>The state of the switch.</returns>
        public WindowsTouchGestures ReadWindowsGestures()
        {
            return _windowsGestures.Read();
        }

        /// <summary>
        /// Describes a finished touch sequence in English for the diagnostics view.
        /// </summary>
        /// <param name="result">The result.</param>
        /// <param name="settings">The gesture settings it is compared with.</param>
        /// <returns>The description.</returns>
        public static string Describe(GestureResult result, GestureSettings settings)
        {
            if (result is null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            string outcome = result.Outcome == GestureOutcome.Swipe ? "swipe " + result.Direction : result.Outcome.ToString();
            return string.Format(
                CultureInfo.InvariantCulture,
                "fingers={0} dx={1:+0.00;-0.00;0.00} dy={2:+0.00;-0.00;0.00} time={3}ms result={4} matchesSetting={5}",
                result.Fingers,
                result.DeltaX,
                result.DeltaY,
                result.DurationMs,
                outcome,
                result.Matches(settings) ? "yes" : "no");
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _devices.Changed -= OnInputsChanged;
            _devices.TouchScreensChanged -= OnTouchScreensChanged;
            _settings.Changed -= OnInputsChanged;
            _power.Changed -= OnPowerChanged;
            _source.ReportReceived -= OnReportReceived;
            _source.Dispose();
        }

        private static string? IgnoreReason(DevicePower? unit)
        {
            // A gesture does nothing while a change runs, during the cooldown, or when the state
            // is not known to be on.
            if (unit is null || unit.Device.State != DeviceState.Ready)
            {
                return "unit not ready";
            }

            if (unit.IsBusy)
            {
                return "power change in progress";
            }

            if (unit.IsCoolingDown)
            {
                return "cooling down";
            }

            if (unit.State == PowerState.Off)
            {
                return "screen already off";
            }

            return unit.State == PowerState.On ? null : "power state " + unit.State;
        }

        private void OnInputsChanged(object? sender, EventArgs e)
        {
            Reconcile();
            CheckTouchMappingIfInputsChanged();
        }

        private void OnTouchScreensChanged(object? sender, EventArgs e)
        {
            // A touch screen appeared or was removed.
            RestartTouch("touch screens changed");
            CheckTouchMapping();
        }

        private void OnPowerChanged(object? sender, EventArgs e)
        {
            // The monitor of the unit is known after its power state was read.
            CheckTouchMappingIfInputsChanged();
        }

        /// <summary>
        /// Checks the touch mapping when the unit's touch screen or monitor changed (start, device connected).
        /// </summary>
        private void CheckTouchMappingIfInputsChanged()
        {
            if (_disposed)
            {
                return;
            }

            string? touchPath = _devices.Current?.Channel.Touch.DevicePath;
            string? monitorPath = _power.Current?.MonitorDevicePath;
            if (string.Equals(touchPath, _checkedTouchPath, StringComparison.OrdinalIgnoreCase)
                && string.Equals(monitorPath, _checkedMonitorPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            CheckTouchMapping();
        }

        /// <summary>
        /// Returns the power state of the unit whose touch screen is being listened to.
        /// </summary>
        private DevicePower? TouchedUnit()
        {
            if (_activePath is null)
            {
                return null;
            }

            foreach (EdgeController device in _devices.Devices)
            {
                if (string.Equals(device.Channel.Touch.DevicePath, _activePath, StringComparison.OrdinalIgnoreCase))
                {
                    return _power.Get(device);
                }
            }

            return null;
        }

        /// <summary>
        /// Registers or removes touch input so that it matches the gesture setting and the paired touch screen.
        /// </summary>
        private void Reconcile()
        {
            if (_disposed)
            {
                return;
            }

            bool enabled = _settings.Current.Gestures.Enabled;
            string? wanted = enabled ? _devices.Current?.Channel.Touch.DevicePath : null;
            if (string.Equals(wanted, _activePath, StringComparison.OrdinalIgnoreCase))
            {
                if (wanted is null)
                {
                    ListenState = !enabled ? TouchListenState.GestureOff
                        : _failedPath is not null ? TouchListenState.RegistrationFailed
                        : TouchListenState.NoTouchScreen;
                }

                return;
            }

            if (_activePath is not null)
            {
                _source.Stop();
                _recognizer.Reset();
                _activePath = null;
                _diagnostics.Record(DiagnosticKind.TouchInput, "stopped");
            }

            if (wanted is null)
            {
                _failedPath = null;
                ListenState = enabled ? TouchListenState.NoTouchScreen : TouchListenState.GestureOff;
                return;
            }

            if (string.Equals(wanted, _failedPath, StringComparison.OrdinalIgnoreCase))
            {
                // Windows already refused this touch screen; try again only after it changes.
                ListenState = TouchListenState.RegistrationFailed;
                return;
            }

            if (_source.Start(wanted))
            {
                _activePath = wanted;
                _failedPath = null;
                ListenState = TouchListenState.Listening;
                _diagnostics.Record(DiagnosticKind.TouchInput, "listening " + DevicePaths.Mask(wanted));
            }
            else
            {
                _failedPath = wanted;
                ListenState = TouchListenState.RegistrationFailed;
                _diagnostics.Record(DiagnosticKind.TouchInput, string.Format(CultureInfo.InvariantCulture, "registration failed (error {0})", _source.LastError));
            }
        }

        private void OnReportReceived(object? sender, TouchReportEventArgs e)
        {
            GestureResult? result = _recognizer.Update(e.TimeMs, e.Contacts);
            if (result is null)
            {
                return;
            }

            GestureSettings setting = _settings.Current.Gestures;
            DevicePower? unit = TouchedUnit();

            // The panel does not turn with the picture: convert the direction when the finger count already matches.
            // The rotation is read only then, never by polling.
            DisplayRotation? rotation = null;
            if (setting.Enabled && result.Outcome == GestureOutcome.Swipe && result.Fingers == setting.Fingers && unit is not null)
            {
                rotation = _power.ReadRotation(unit);
                result = result.WithDirection(GestureOrientation.ToScreen(result.Direction, rotation.Value));
            }

            LastGesture = result;
            if (_diagnostics.IsEnabled)
            {
                string detail = Describe(result, setting);
                _diagnostics.Record(DiagnosticKind.Gesture, rotation.HasValue ? detail + " rotation=" + rotation.Value : detail);
            }

            if (!result.Matches(setting))
            {
                return;
            }

            LastRotation = rotation;
            TurnOff(unit);
        }

        /// <summary>
        /// Turns off the screen of the touched unit through <see cref="PowerService"/>, unless the gesture must be
        /// ignored.
        /// </summary>
        private async void TurnOff(DevicePower? unit)
        {
            string? reason = IgnoreReason(unit);
            if (unit is null || reason is not null)
            {
                SetAction("ignored: " + (reason ?? "unit not ready"));
                return;
            }

            SetAction("turning screen off");
            bool done = await _power.SetDeviceAsync(unit.Device, false).ConfigureAwait(true);
            if (_disposed)
            {
                return;
            }

            if (done)
            {
                SetAction("screen turned off");
                return;
            }

            SetAction("failed: " + unit.LastFailure);

            // A failure is reported only when the change was tried (not when it was refused beforehand).
            if (unit.LastFailure != PowerFailure.None)
            {
                ScreenOffFailed?.Invoke(this, EventArgs.Empty);
            }
        }

        private void SetAction(string action)
        {
            LastAction = action;
            _diagnostics.Record(DiagnosticKind.Gesture, "action: " + action);
        }
    }
}
