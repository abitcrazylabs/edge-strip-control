using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Diagnostics;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Dialogs;
using EdgeStripControl.UI.Localization;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;
using PowerState = EdgeStripControl.Core.Model.PowerState;

namespace EdgeStripControl.UI
{
    /// <summary>
    /// Owns the system tray icon and its menu for the lifetime of the application, and opens the main window and the
    /// About window on demand.
    /// </summary>
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private const int NoticeTimeoutMs = 5000;
        private const int MenuPadding = 2;
        private const int VersionFieldCount = 3;

        /// <summary>Longest tooltip Windows Forms accepts for a notification icon.</summary>
        private const int MaxTooltipLength = 63;

        private readonly ContextMenuStrip _menu;
        private readonly NotifyIcon _notifyIcon;
        private readonly DeviceManager _devices;
        private readonly PowerService _power;
        private readonly ApplyScheduler _scheduler;
        private readonly SettingsService _settings;
        private readonly PresetService _presets;
        private readonly GestureService _gestures;
        private readonly ISystemAppearance _appearance;
        private readonly DiagnosticsLog _diagnosticsLog;
        private readonly ISystemBroadcasts _broadcasts;
        private readonly IShellLauncher _launcher;
        private readonly IDpiProbe _dpiProbe;
        private readonly IStartupRegistration _startupRegistration;
        private readonly SystemPowerMonitor _systemPower;
        private readonly AppConfigStatus _appConfigStatus;
        private MainForm? _mainForm;
        private AboutDialog? _aboutDialog;
        private Icon? _trayIcon;
        private bool? _trayIconDark;
        private TrayIconState? _trayIconState;
        private Font _menuFont;
        private Font? _boldFont;
        private string? _appliedLanguage;
        private TextSize _appliedTextSize;
        private bool _icueNoticeShown;
        private bool _multiNoticeShown;
        private bool _quitting;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="TrayApplicationContext"/> class and shows the tray icon.
        /// </summary>
        /// <param name="settingsStatus">How the settings were obtained; problems are reported once.</param>
        /// <param name="appConfigStatus">What happened to EdgeStripControl.exe.config at startup; reported once if the windows may look blurry.</param>
        /// <param name="devices">The device manager; started by this context.</param>
        /// <param name="power">Turns the screen on and off.</param>
        /// <param name="scheduler">Writes display changes.</param>
        /// <param name="settings">The settings.</param>
        /// <param name="presets">The presets of the current device.</param>
        /// <param name="gestures">The gesture service (failures of turning the screen off by gesture; main window).</param>
        /// <param name="appearance">Reads the Windows light/dark mode and the taskbar color.</param>
        /// <param name="diagnosticsLog">The diagnostics log used by the Diagnostics tab.</param>
        /// <param name="broadcasts">Windows setting changes and requests from a second instance.</param>
        /// <param name="launcher">Opens the Releases page (Check for updates), the project page, and the settings folder.</param>
        /// <param name="dpiProbe">Reads DPI information for the Diagnostics tab.</param>
        /// <param name="startupRegistration">"Start with Windows" (main window).</param>
        /// <param name="systemPower">The recorded Windows power events (main window, Diagnostics tab).</param>
        public TrayApplicationContext(
            SettingsLoadStatus settingsStatus,
            AppConfigStatus appConfigStatus,
            DeviceManager devices,
            PowerService power,
            ApplyScheduler scheduler,
            SettingsService settings,
            PresetService presets,
            GestureService gestures,
            ISystemAppearance appearance,
            DiagnosticsLog diagnosticsLog,
            ISystemBroadcasts broadcasts,
            IShellLauncher launcher,
            IDpiProbe dpiProbe,
            IStartupRegistration startupRegistration,
            SystemPowerMonitor systemPower)
        {
            _dpiProbe = dpiProbe ?? throw new ArgumentNullException(nameof(dpiProbe));
            _startupRegistration = startupRegistration ?? throw new ArgumentNullException(nameof(startupRegistration));
            _systemPower = systemPower ?? throw new ArgumentNullException(nameof(systemPower));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _presets = presets ?? throw new ArgumentNullException(nameof(presets));
            _gestures = gestures ?? throw new ArgumentNullException(nameof(gestures));
            _appearance = appearance ?? throw new ArgumentNullException(nameof(appearance));
            _diagnosticsLog = diagnosticsLog ?? throw new ArgumentNullException(nameof(diagnosticsLog));
            _broadcasts = broadcasts ?? throw new ArgumentNullException(nameof(broadcasts));
            _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));

            ApplyAppTheme();

            // The language and text size were applied by the composition root before this context was created.
            _appliedLanguage = _settings.Current.Language;
            _appliedTextSize = _settings.Current.TextSize;

            // The menu is filled each time it opens, so it always shows the current state.
            _menu = new ContextMenuStrip();
            _menuFont = CreateMenuFont();
            ThemedMenu.Style(_menu, _menuFont, MenuPadding);
            _menu.Opening += (sender, e) => FillMenu();

            _notifyIcon = new NotifyIcon
            {
                Text = Strings.AppName,
                ContextMenuStrip = _menu,
            };
            UpdateTrayIcon();
            _notifyIcon.Visible = true;
            _notifyIcon.MouseClick += OnNotifyIconMouseClick;

            ShowSettingsNotice(settingsStatus);

            // Checked once the message loop runs, when Windows Forms has set the DPI awareness.
            _appConfigStatus = appConfigStatus;
            if (appConfigStatus == AppConfigStatus.Created || appConfigStatus == AppConfigStatus.CreateFailed)
            {
                Application.Idle += OnFirstIdleCheckDpi;
            }

            _broadcasts.SettingsChanged += OnSystemSettingsChanged;
            _broadcasts.ShowMainWindowRequested += OnShowMainWindowRequested;
            _settings.Changed += OnSettingsChanged;
            _devices.Changed += OnDevicesChanged;
            _power.Changed += OnPowerChanged;
            _gestures.ScreenOffFailed += OnGestureScreenOffFailed;
            StartDevices();
        }

        /// <summary>
        /// Opens the main window, or brings it to the front if it is already open.
        /// </summary>
        public void OpenMainWindow()
        {
            if (_mainForm is not null)
            {
                if (_mainForm.WindowState == FormWindowState.Minimized)
                {
                    _mainForm.WindowState = FormWindowState.Normal;
                }

                _mainForm.Activate();
                return;
            }

            // Created on demand and released when closed.
            _mainForm = new MainForm(_devices, _power, _scheduler, _settings, _presets, _gestures, _diagnosticsLog, _dpiProbe, _startupRegistration, _systemPower);
            _mainForm.FormClosed += OnMainFormClosed;
            _mainForm.Show();
            _mainForm.Activate();
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _quitting = true;
                Application.Idle -= OnFirstIdleCheckDpi;
                _broadcasts.SettingsChanged -= OnSystemSettingsChanged;
                _broadcasts.ShowMainWindowRequested -= OnShowMainWindowRequested;
                _settings.Changed -= OnSettingsChanged;
                _devices.Changed -= OnDevicesChanged;
                _power.Changed -= OnPowerChanged;
                _gestures.ScreenOffFailed -= OnGestureScreenOffFailed;
                _mainForm?.Close();
                _aboutDialog?.Close();

                // Hide first so no stale icon remains in the notification area.
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _trayIcon?.Dispose();
                _trayIcon = null;
                _menu.Dispose();
                _menuFont.Dispose();
                _boldFont?.Dispose();
                _boldFont = null;
                _disposed = true;
            }

            base.Dispose(disposing);
        }

        private static string ProgramVersion()
        {
            Version? version = typeof(TrayApplicationContext).Assembly.GetName().Version;
            return version is null ? string.Empty : version.ToString(VersionFieldCount);
        }

        private static Font CreateMenuFont()
        {
            // The chosen text size (9, 10, or 11 points, like the windows) in the font of the language.
            return UiFonts.CreateInPoints(UiFonts.SizeInPoints);
        }

        private static string StatusText(DeviceState state, PowerState power)
        {
            return state switch
            {
                DeviceState.Ready when power == PowerState.NoDisplay => Strings.TrayStatusNoDisplay,
                DeviceState.Ready when power == PowerState.Off => Strings.TrayStatusScreenOff,
                DeviceState.Ready => Strings.TrayStatusConnected,
                DeviceState.Connecting => Strings.TrayStatusConnecting,
                DeviceState.Error => Strings.TrayStatusError,
                _ => Strings.TrayStatusNotConnected,
            };
        }

        private void ApplyAppTheme()
        {
            ThemeMode mode = _settings.Current.Theme;
            bool dark = mode == ThemeMode.Dark || (mode == ThemeMode.System && _appearance.AppsUseDarkMode());
            if (UiTheme.Current.IsDark != dark)
            {
                UiTheme.Apply(dark);
            }
        }

        private static TrayIconState TrayState(DeviceState state, PowerState power)
        {
            // The same cases as StatusText, so the icon and the menu's status line always agree.
            return state switch
            {
                DeviceState.Ready when power == PowerState.NoDisplay => TrayIconState.NoDisplay,
                DeviceState.Ready when power == PowerState.Off => TrayIconState.ScreenOff,
                DeviceState.Ready => TrayIconState.Connected,
                DeviceState.Connecting => TrayIconState.Connecting,
                DeviceState.Error => TrayIconState.Error,
                _ => TrayIconState.NotFound,
            };
        }

        private void UpdateTrayIcon()
        {
            DeviceState state = _devices.State;
            DevicePower? power = state == DeviceState.Ready ? _power.Current : null;
            PowerState powerState = power?.State ?? PowerState.Unknown;

            // The tooltip repeats the menu's status line. Windows Forms rejects tooltips of 64 or more characters.
            string text = StatusText(state, powerState);
            if (text.Length > MaxTooltipLength)
            {
                text = text.Substring(0, MaxTooltipLength);
            }

            if (!string.Equals(_notifyIcon.Text, text, StringComparison.Ordinal))
            {
                _notifyIcon.Text = text;
            }

            // The icon shows the state, in the version for the taskbar color, which can differ from
            // the app color. It is replaced only when either changes.
            TrayIconState shown = TrayState(state, powerState);
            bool dark = _appearance.TaskbarUsesDarkMode();
            if (_trayIconDark == dark && _trayIconState == shown)
            {
                return;
            }

            Icon icon = AppIcons.Tray(shown, dark, SystemInformation.SmallIconSize);
            _notifyIcon.Icon = icon;
            _trayIcon?.Dispose();
            _trayIcon = icon;
            _trayIconDark = dark;
            _trayIconState = shown;
        }

        private void ClearMenu()
        {
            while (_menu.Items.Count > 0)
            {
                ToolStripItem old = _menu.Items[0];
                _menu.Items.RemoveAt(0);
                old.Dispose();
            }
        }

        private void FillMenu()
        {
            ApplyAppTheme();

            // Windows Forms may rescale the menu font for the monitor's DPI; the font is already a point size, so
            // the chosen size is restored before the menu is shown (as the windows do after a DPI change).
            if (!ReferenceEquals(_menu.Font, _menuFont))
            {
                _menu.Font = _menuFont;
            }

            _menu.SuspendLayout();
            ClearMenu();

            DeviceState state = _devices.State;
            DevicePower? power = state == DeviceState.Ready ? _power.Current : null;
            PowerState powerState = power?.State ?? PowerState.Unknown;
            bool off = powerState == PowerState.Off;

            // Presets change the display, which is not possible while the screen is off or has no picture signal.
            bool ready = state == DeviceState.Ready && !off && powerState != PowerState.NoDisplay;

            ThemedMenu.AddItem(_menu, StatusText(state, powerState), false, false, null);
            if (state == DeviceState.Error)
            {
                ThemedMenu.AddItem(_menu, Strings.TrayRetry, false, true, OnRetryClick);
            }

            ThemedMenu.AddSeparator(_menu);

            // Turn the screen off, or on when it is off. Only when the state was read back from the hardware.
            bool turnOn = off;
            ThemedMenu.AddItem(
                _menu,
                turnOn ? Strings.TrayScreenOn : Strings.TrayScreenOff,
                false,
                power is not null && power.CanChange,
                (sender, e) => SetScreenPower(turnOn));

            ToolStripMenuItem presetsItem = ThemedMenu.AddItem(_menu, Strings.TrayPresets, false, ready, null);
            if (ready)
            {
                ThemedMenu.Style((ToolStripDropDownMenu)presetsItem.DropDown, _menuFont, MenuPadding);
                FillPresetMenu(presetsItem.DropDown);
            }

            ThemedMenu.AddSeparator(_menu);

            // "Open" is the default action (left click), shown in bold.
            ToolStripMenuItem open = ThemedMenu.AddItem(_menu, Strings.TrayOpen, false, true, (sender, e) => OpenMainWindow());
            _boldFont ??= new Font(_menuFont, FontStyle.Bold);
            open.Font = _boldFont;

            // The program never uses the network: "Check for updates" opens the Releases page in the browser, where
            // the user compares the version shown in About.
            ThemedMenu.AddItem(_menu, Strings.TrayCheckUpdates, false, true, (sender, e) => _launcher.Open(ShellTarget.ReleasesPage));
            ThemedMenu.AddItem(_menu, Strings.TrayAbout, false, true, (sender, e) => OpenAbout());
            ThemedMenu.AddSeparator(_menu);
            ThemedMenu.AddItem(_menu, Strings.TrayQuit, false, true, OnQuitClick);
            _menu.ResumeLayout();
        }

        private void FillPresetMenu(ToolStripDropDown menu)
        {
            Preset? shown = _presets.Shown();
            foreach (Preset preset in _presets.BuiltIns)
            {
                AddPreset(menu, preset, shown);
            }

            if (_presets.UserPresets.Count > 0)
            {
                ThemedMenu.AddSeparator(menu);
                foreach (Preset preset in _presets.UserPresets)
                {
                    AddPreset(menu, preset, shown);
                }
            }

            Preset? initial = _presets.Initial;
            if (initial is not null)
            {
                ThemedMenu.AddSeparator(menu);
                AddPreset(menu, initial, shown);
            }
        }

        private void AddPreset(ToolStripDropDown menu, Preset preset, Preset? shown)
        {
            bool isShown = shown is not null && string.Equals(shown.Id, preset.Id, StringComparison.Ordinal);
            ThemedMenu.AddItem(menu, PresetBar.NameOf(preset), isShown, true, (sender, e) => ChooseAndApply(preset));
        }

        private async void ChooseAndApply(Preset preset)
        {
            // From the tray there is no window to review the values, so the preset is written at once whatever the
            // apply mode.
            _presets.Choose(preset);
            await _scheduler.ApplyNowAsync().ConfigureAwait(true);
        }

        private async void SetScreenPower(bool on)
        {
            // No confirmation. A failure is shown in the main window when it is open, otherwise as a notification.
            bool done = await _power.SetCurrentAsync(on).ConfigureAwait(true);
            if (!done && _mainForm is null && !_disposed)
            {
                _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.AppName, Strings.PowerFailedText, ToolTipIcon.Warning);
            }
        }

        private void OnGestureScreenOffFailed(object? sender, EventArgs e)
        {
            // Same as the tray menu: the open main window shows the failure in its status line.
            if (_mainForm is null && !_disposed)
            {
                _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.AppName, Strings.PowerFailedText, ToolTipIcon.Warning);
            }
        }

        private void OpenAbout()
        {
            OpenAbout(null);
        }

        private void OpenAbout(Point? location)
        {
            if (_aboutDialog is not null)
            {
                _aboutDialog.Activate();
                return;
            }

            // Modeless, so the tray menu keeps working; released when closed.
            _aboutDialog = new AboutDialog(_launcher, ProgramVersion());
            if (location is Point place)
            {
                _aboutDialog.StartPosition = FormStartPosition.Manual;
                _aboutDialog.Location = place;
            }

            _aboutDialog.DiagnosticsRequested += OnDiagnosticsRequested;
            _aboutDialog.FormClosed += (sender, e) => _aboutDialog = null;
            _aboutDialog.Show();
            _aboutDialog.Activate();
        }

        private void OnDiagnosticsRequested(object? sender, EventArgs e)
        {
            _aboutDialog?.Close();
            OpenMainWindow();
            _mainForm?.EnableDiagnostics();
        }

        private void OnMainFormClosed(object? sender, FormClosedEventArgs e)
        {
            _mainForm = null;

            // Collect once after the window has been disposed (posted, so it runs after the close completes).
            SynchronizationContext.Current?.Post(_ => CollectClosedWindow(), null);

            // The first time the user closes the window, say once that the program keeps running.
            // Not when quitting, and not when Windows is shutting down or signing out.
            if (_quitting || e.CloseReason != CloseReason.UserClosing || _settings.Current.FirstCloseNoticeShown)
            {
                return;
            }

            _settings.Update(_settings.Current.WithFirstCloseNoticeShown(true));
            _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.AppName, Strings.NoticeStillRunning, ToolTipIcon.Info);
        }

        /// <summary>Collects the memory of the closed main window.</summary>
        private static void CollectClosedWindow()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private void ShowSettingsNotice(SettingsLoadStatus status)
        {
            string? text = status switch
            {
                SettingsLoadStatus.RecoveredFromCorruptFile => Strings.SettingsRecoveredText,
                SettingsLoadStatus.NewerVersion => Strings.SettingsNewerVersionText,
                SettingsLoadStatus.Unavailable => Strings.SettingsUnavailableText,
                _ => null,
            };

            if (text is not null)
            {
                _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.AppName, text, ToolTipIcon.Warning);
            }
        }

        /// <summary>
        /// Runs once, when the message loop first becomes idle: if EdgeStripControl.exe.config was missing at startup
        /// and this run is not per-monitor DPI aware, tells the user.
        /// </summary>
        private void OnFirstIdleCheckDpi(object? sender, EventArgs e)
        {
            Application.Idle -= OnFirstIdleCheckDpi;
            if (_disposed || _dpiProbe.IsPerMonitorAware())
            {
                return;
            }

            string text = _appConfigStatus == AppConfigStatus.Created ? Strings.AppConfigCreatedText : Strings.AppConfigMissingText;
            _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.AppName, text, ToolTipIcon.Warning);
        }

        private async void StartDevices()
        {
            await _devices.StartAsync().ConfigureAwait(true);
        }

        private async void OnRetryClick(object? sender, EventArgs e)
        {
            await _devices.RescanAsync().ConfigureAwait(true);
        }

        private void OnSystemSettingsChanged(object? sender, EventArgs e)
        {
            // Light/dark mode or the taskbar color may have changed.
            UpdateTrayIcon();
            ApplyAppTheme();
        }

        private void OnSettingsChanged(object? sender, EventArgs e)
        {
            ApplyAppTheme();

            AppSettings current = _settings.Current;
            bool languageChanged = current.Language is not null && !string.Equals(current.Language, _appliedLanguage, StringComparison.Ordinal);
            if (languageChanged || current.TextSize != _appliedTextSize)
            {
                ApplyTextSettings(current);
            }
        }

        private void ApplyTextSettings(AppSettings current)
        {
            // Texts, font, and text size first, then everything that is open. The tray menu is closed (both are
            // chosen in the main window) and is refilled when it next opens.
            if (current.Language is not null && !string.Equals(current.Language, _appliedLanguage, StringComparison.Ordinal))
            {
                _appliedLanguage = current.Language;
                UiLanguage.Apply(current.Language);
            }

            _appliedTextSize = current.TextSize;
            UiFonts.SetTextSize(current.TextSize);

            ClearMenu();
            Font oldMenuFont = _menuFont;
            _menuFont = CreateMenuFont();
            _menu.Font = _menuFont;
            oldMenuFont.Dispose();
            _boldFont?.Dispose();
            _boldFont = null;

            _mainForm?.ApplyTextSettings();
            UpdateTrayIcon();

            // The About window is built with its texts and sizes; open it again in the same place.
            AboutDialog? about = _aboutDialog;
            if (about is not null)
            {
                Point location = about.Location;
                about.Close();
                OpenAbout(location);
                _mainForm?.Activate();
            }
        }

        private void OnShowMainWindowRequested(object? sender, EventArgs e)
        {
            // A second copy of the program was started: show this one instead.
            OpenMainWindow();
        }

        private void OnPowerChanged(object? sender, EventArgs e)
        {
            UpdateTrayIcon();
            UpdateOffScreenGuard();
        }

        private void UpdateOffScreenGuard()
        {
            DevicePower? power = _power.Current;
            OffScreenGuard.TurnedOffMonitor = power is not null && power.State == PowerState.Off ? power.MonitorName : null;
        }

        private void OnDevicesChanged(object? sender, EventArgs e)
        {
            UpdateTrayIcon();
            UpdateOffScreenGuard();

            // Warn once each time access fails while iCUE is running; never while everything works.
            if (_devices.IcueSuspected && !_icueNoticeShown)
            {
                _icueNoticeShown = true;
                _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.NoticeIcueTitle, Strings.IcueBlockingText, ToolTipIcon.Warning);
            }
            else if (!_devices.IcueSuspected)
            {
                _icueNoticeShown = false;
            }

            // More than one unit: say once (per detection) that only #1 is controlled.
            if (_devices.UncontrolledCount > 0 && !_multiNoticeShown)
            {
                _multiNoticeShown = true;
                _notifyIcon.ShowBalloonTip(NoticeTimeoutMs, Strings.MultiTitle, Strings.MultiText, ToolTipIcon.Info);
            }
            else if (_devices.UncontrolledCount == 0 && _devices.State != DeviceState.Connecting)
            {
                _multiNoticeShown = false;
            }
        }

        private void OnNotifyIconMouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                OpenMainWindow();
            }
        }

        private async void OnQuitClick(object? sender, EventArgs e)
        {
            if (_quitting)
            {
                return;
            }

            _quitting = true;
            bool exiting = false;
            try
            {
                // Unapplied changes (manual mode) are asked about first; Cancel keeps the application running.
                MainForm? form = _mainForm;
                if (form is not null)
                {
                    if (!await form.ConfirmPendingChangesAsync().ConfigureAwait(true))
                    {
                        if (!form.IsDisposed)
                        {
                            form.Activate();
                        }

                        return;
                    }

                    if (!form.IsDisposed)
                    {
                        form.CloseConfirmed();
                    }
                }

                _aboutDialog?.Close();
                exiting = true;
                _notifyIcon.Visible = false;
                ExitThread();
            }
            finally
            {
                // Stays set when exiting, so closing the windows does not show the first-close notice.
                _quitting = exiting;
            }
        }
    }
}
