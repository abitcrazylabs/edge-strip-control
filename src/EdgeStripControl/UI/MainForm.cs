using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Pairing;
using EdgeStripControl.Diagnostics;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Dialogs;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;
using PowerState = EdgeStripControl.Core.Model.PowerState;

namespace EdgeStripControl.UI
{
    /// <summary>
    /// The main window: device row with the power switch, Display/Settings tabs, a notice (more than one unit, screen
    /// power not available), a touch mapping notice with "Adjust…", the display page with the picture and color cards
    /// and the preset row (or a status page when the device cannot be adjusted or the screen is off), the Settings
    /// page, and the status line.
    /// </summary>
    internal sealed class MainForm : Form, ISurface
    {
        // The window is at least this wide (logical units at 9 pt) and grows when a row needs more room.
        private const int WindowWidth = 420;
        private const int ScreenMargin = 12;
        private const int TabDisplay = 0;
        private const int TabSettings = 1;
        private const int TabDiagnostics = 2;
        private const int IconPixels = 32;
        private const int TemperatureTipMs = 5000;

        private readonly DeviceManager _devices;
        private readonly PowerService _power;
        private readonly ApplyScheduler _scheduler;
        private readonly SettingsService _settings;
        private readonly PresetService _presets;
        private readonly GestureService _gestures;
        private readonly List<Font> _retiredFonts = new List<Font>();
        private Font _font;
        private readonly Icon _icon;
        private readonly ToolTip _toolTip;

        private readonly StackPanel _root;
        private readonly DeviceHeader _header;
        private readonly SegmentedControl _tabs;
        private readonly NoticeBox _notice;
        private readonly NoticeBox _touchNotice;
        private readonly StackPanel _displayPage;
        private readonly CardPanel _colorCard;
        private readonly ExpanderRow _colorHeader;
        private readonly SliderRow[] _sliders;
        private readonly SliderRow _temperature;
        private readonly ToolTip _temperatureTip;
        private readonly PresetBar _presetBar;
        private readonly StatusPanel _statusPanel;
        private readonly SettingsPage _settingsPage;
        private readonly DiagnosticsPage _diagnosticsPage;
        private readonly StatusLine _statusLine;

        private bool _positioned;
        private bool _moving;

        // The temperature the user chose last; several temperatures can have the same gains.
        private int _chosenKelvin;
        private bool _inWindowLayout;

        // The width the rows need (pixels), measured again only after the texts, the font, or the DPI changed;
        // -1 when it must be measured again.
        private int _contentWidth = -1;
        private bool _closeConfirmed;
        private bool _confirming;
        private bool _diagnosticsMode;
        private PanelAction _panelAction;

        /// <summary>Initializes a new instance of the <see cref="MainForm"/> class.</summary>
        /// <param name="devices">The device manager.</param>
        /// <param name="power">Turns the screen on and off.</param>
        /// <param name="scheduler">Writes display changes.</param>
        /// <param name="settings">The settings.</param>
        /// <param name="presets">The presets of the current device.</param>
        /// <param name="gestures">The gesture service: touch mapping notice, Windows gesture switch, Diagnostics tab.</param>
        /// <param name="diagnosticsLog">The diagnostics log, used by the Diagnostics tab.</param>
        /// <param name="dpiProbe">Reads DPI information for the Diagnostics tab.</param>
        /// <param name="startupRegistration">"Start with Windows" on the Settings page; its state is also shown on the Diagnostics tab.</param>
        /// <param name="systemPower">The recorded Windows power events, for the Diagnostics tab.</param>
        public MainForm(DeviceManager devices, PowerService power, ApplyScheduler scheduler, SettingsService settings, PresetService presets, GestureService gestures, DiagnosticsLog diagnosticsLog, IDpiProbe dpiProbe, IStartupRegistration startupRegistration, SystemPowerMonitor systemPower)
        {
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _presets = presets ?? throw new ArgumentNullException(nameof(presets));
            _gestures = gestures ?? throw new ArgumentNullException(nameof(gestures));

            SuspendLayout();
            _font = UiFonts.CreateWindowFont(DeviceDpi);
            Font = _font;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            Text = Strings.AppName;
            _icon = AppIcons.App(new Size(IconPixels, IconPixels));
            Icon = _icon;
            _toolTip = new ToolTip();

            _root = new StackPanel { LogicalPadding = new Padding(10, 4, 10, 4), Spacing = 8 };
            _header = new DeviceHeader();
            _header.PowerSwitch.Enabled = false;
            _header.PowerSwitch.UserToggled += OnPowerToggled;

            _tabs = new SegmentedControl();
            _tabs.UserSelectionChanged += (sender, e) => ShowSelectedPage();
            _notice = new NoticeBox();
            _touchNotice = new NoticeBox(withAction: true);
            _touchNotice.ActionButton!.Click += OnAdjustTouchClick;

            _sliders = new[]
            {
                CreateSlider(DisplaySetting.Brightness, Color.Empty),
                CreateSlider(DisplaySetting.Contrast, Color.Empty),
                CreateSlider(DisplaySetting.Backlight, Color.Empty),
                CreateSlider(DisplaySetting.Red, UiTheme.Current.RedFill),
                CreateSlider(DisplaySetting.Green, UiTheme.Current.GreenFill),
                CreateSlider(DisplaySetting.Blue, UiTheme.Current.BlueFill),
            };

            _temperatureTip = new ToolTip { UseAnimation = false, UseFading = false };
            _temperature = new SliderRow { ValueScale = new TemperatureScale(), FillColor = UiTheme.Current.TemperatureFill };
            _temperature.UserValueChanged += OnTemperatureChanged;
            _temperature.MouseEnter += (sender, e) => ShowTemperatureTip();
            _temperature.MouseLeave += (sender, e) => HideTemperatureTip();
            _temperature.MouseUp += OnTemperatureMouseUp;
            _temperature.LostFocus += (sender, e) => HideTemperatureTip();

            var pictureCard = new CardPanel();
            pictureCard.Controls.AddRange(new Control[] { _sliders[0], _sliders[1], _sliders[2], _temperature });

            _colorHeader = new ExpanderRow();
            _colorHeader.UserToggled += (sender, e) => UpdateColorCard();
            _colorCard = new CardPanel();
            _colorCard.Controls.AddRange(new Control[] { _colorHeader, _sliders[3], _sliders[4], _sliders[5] });

            _presetBar = new PresetBar(_presets, _toolTip);

            _displayPage = new StackPanel { Spacing = 8 };
            _displayPage.Controls.AddRange(new Control[] { pictureCard, _colorCard, _presetBar.Row });

            _statusPanel = new StatusPanel();
            _statusPanel.ActionButton.Click += OnPanelActionClick;

            _settingsPage = new SettingsPage(_settings, _gestures.ReadWindowsGestures, startupRegistration);
            _settingsPage.AdjustTouchMappingRequested += OnAdjustTouchClick;
            _diagnosticsPage = new DiagnosticsPage(_devices, _power, _gestures, _settings, diagnosticsLog ?? throw new ArgumentNullException(nameof(diagnosticsLog)), dpiProbe, startupRegistration, systemPower);

            _statusLine = new StatusLine();
            _statusLine.ApplyButton.Click += OnApplyClick;

            _root.Controls.AddRange(new Control[] { _header, _tabs, _notice, _touchNotice, _displayPage, _statusPanel, _settingsPage, _diagnosticsPage, _statusLine });
            Controls.Add(_root);

            ApplyTexts();
            UpdateColorCard();
            ResumeLayout(false);
        }

        /// <inheritdoc />
        public Color SurfaceColor => UiTheme.Current.WindowBack;

        /// <summary>
        /// Asks what to do with changes that are not applied (manual mode only) before the window closes or the
        /// application quits: apply, discard, or cancel.
        /// </summary>
        /// <returns><see langword="true"/> if closing may continue: nothing was pending, the changes were discarded, or they were applied successfully.</returns>
        public async Task<bool> ConfirmPendingChangesAsync()
        {
            if (_settings.Current.ApplyMode != ApplyMode.Manual || _scheduler.Pending is null)
            {
                return true;
            }

            if (_confirming)
            {
                return false;
            }

            _confirming = true;
            try
            {
                DialogResult answer;
                using (var dialog = new PendingChangesDialog(DescribePendingChanges()))
                {
                    answer = dialog.ShowDialogOver(this);
                }

                switch (answer)
                {
                    case DialogResult.Yes:
                        await _scheduler.ApplyNowAsync().ConfigureAwait(true);
                        return _scheduler.Status != ApplyStatus.Failed && _scheduler.Pending is null;
                    case DialogResult.No:
                        _scheduler.Discard();
                        return true;
                    default:
                        return false;
                }
            }
            finally
            {
                _confirming = false;
            }
        }

        /// <summary>
        /// Turns on diagnostics mode: adds the read-only Diagnostics tab, selects it, and starts recording events.
        /// </summary>
        public void EnableDiagnostics()
        {
            if (!_diagnosticsMode)
            {
                _diagnosticsMode = true;
                ApplyTexts();
                _diagnosticsPage.Start();
            }

            _tabs.SelectedIndex = TabDiagnostics;
            UpdateView();
        }

        /// <summary>
        /// Shows the window in the current language and text size: the font, every text, and the layout.
        /// </summary>
        public void ApplyTextSettings()
        {
            ApplyUiFont();
            ApplyTexts();
            _settingsPage.ApplyTexts();
            _presetBar.ApplyTexts();
            _diagnosticsPage.ApplyTexts();
            UpdateView();

            // Every row measures its new texts, also on the pages that are hidden now.
            LayoutRefresh.All(_root);
            LayoutWindow();
        }

        /// <summary>
        /// Closes the window without asking again (after <see cref="ConfirmPendingChangesAsync"/> returned
        /// <see langword="true"/>).
        /// </summary>
        public void CloseConfirmed()
        {
            _closeConfirmed = true;
            Close();
        }

        /// <inheritdoc />
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _devices.Changed += OnModelChanged;
            _power.Changed += OnPowerChanged;
            _scheduler.Changed += OnModelChanged;
            _settings.Changed += OnModelChanged;
            _presets.Changed += OnModelChanged;
            _gestures.Changed += OnModelChanged;

            // The tray context applies the light/dark choice (settings or Windows); this window repaints.
            UiTheme.Changed += OnThemeChanged;
            ApplyThemeColors();
            UpdateView();
            LayoutWindow();
            PlaceNearTray();

            // The screen power is read when the window opens.
            RefreshPower(force: true);

            // The touch mapping is checked when the window opens.
            _gestures.CheckTouchMapping();
        }

        /// <inheritdoc />
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);

            // Another tool may have turned the screen on or off; read it again when the window gets the focus.
            RefreshPower(force: false);

            // The user may come back from the Windows touch mapping tool ("Adjust…"): read the mapping again
            // (one read-only registry key), so the notice disappears once touch is mapped correctly.
            _gestures.CheckTouchMapping();
        }

        /// <inheritdoc />
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            // Windows shutdown, sign-out, or the application ending: pending changes are discarded
            // without asking (OnFormClosed). Otherwise ask first when changes are not applied.
            bool userClose = e.CloseReason == CloseReason.UserClosing || e.CloseReason == CloseReason.None;
            if (e.Cancel || _closeConfirmed || !userClose
                || _settings.Current.ApplyMode != ApplyMode.Manual || _scheduler.Pending is null)
            {
                return;
            }

            e.Cancel = true;
            BeginInvoke(new Action(ConfirmAndClose));
        }

        /// <inheritdoc />
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _devices.Changed -= OnModelChanged;
            _power.Changed -= OnPowerChanged;
            _scheduler.Changed -= OnModelChanged;
            _settings.Changed -= OnModelChanged;
            _presets.Changed -= OnModelChanged;
            _gestures.Changed -= OnModelChanged;
            UiTheme.Changed -= OnThemeChanged;
            _diagnosticsPage.Stop();

            // Changes not applied by now are dropped (the user chose Discard, or Windows is shutting down).
            if (_settings.Current.ApplyMode == ApplyMode.Manual)
            {
                _scheduler.Discard();
            }

            base.OnFormClosed(e);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
                _temperatureTip.Dispose();
                _icon.Dispose();
                _font.Dispose();
                foreach (Font retired in _retiredFonts)
                {
                    retired.Dispose();
                }

                _retiredFonts.Clear();
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc />
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Dark or light title bar to match the content; rounded corners on Windows 11.
            UiTheme.ApplyFrame(this);

            // Use the window font for this monitor's DPI (Windows Forms may have scaled the font while creating the window).
            ApplyUiFont();
        }

        /// <inheritdoc />
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            return base.ProcessDialogKey(keyData);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutWindow();
        }

        /// <inheritdoc />
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            _contentWidth = -1;

            // Windows Forms may have scaled the window font for the new DPI; use the window font of the chosen
            // text size for this monitor's DPI (UiFonts.CreateWindowFont), so text and layout match.
            ApplyUiFont();
            LayoutRefresh.All(_root);
            LayoutWindow();
        }

        /// <inheritdoc />
        protected override void OnResizeBegin(EventArgs e)
        {
            base.OnResizeBegin(e);
            _moving = true;
        }

        /// <inheritdoc />
        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            _moving = false;
            LeaveOffScreen();
        }

        /// <inheritdoc />
        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);

            // Moved without dragging, for example with Win+Shift+arrow; wait until Windows has finished the move.
            if (!_moving && _positioned && OffScreenGuard.FindTarget(this) is not null)
            {
                BeginInvoke(new Action(LeaveOffScreen));
            }
        }

        private void ApplyUiFont()
        {
            if (UiFonts.IsWindowFont(Font, DeviceDpi))
            {
                return;
            }

            // The previous font is kept until the window is disposed: Windows Forms may still hold on
            // to it (for example to scale it for another DPI), and a disposed font then fails.
            _retiredFonts.Add(_font);
            _contentWidth = -1;
            _font = UiFonts.CreateWindowFont(DeviceDpi);
            Font = _font;
        }

        private void ShowSelectedPage()
        {
            // The Windows gesture switch and "Start with Windows" are read when the Settings page is shown, not
            // polled.
            if (_tabs.SelectedIndex == TabSettings)
            {
                _settingsPage.ReadWindowsGestureSwitch();
                _settingsPage.ReadStartup();
            }

            UpdateView();

            // The page that is now shown may have been laid out with older texts or another font.
            LayoutRefresh.All(_root);
            LayoutWindow();
        }

        private SliderRow CreateSlider(DisplaySetting setting, Color fill)
        {
            var slider = new SliderRow
            {
                Maximum = DisplaySettings.MaxValue(setting),
                FillColor = fill,
                Tag = setting,
            };
            slider.UserValueChanged += OnSliderChanged;
            return slider;
        }

        private void ApplyTexts()
        {
            _contentWidth = -1;
            _header.DeviceName = Strings.DeviceName;
            _header.PowerLabel = Strings.Power;
            if (_diagnosticsMode)
            {
                _tabs.SetItems(Strings.TabDisplay, Strings.TabSettings, Strings.TabDiagnostics);
            }
            else
            {
                _tabs.SetItems(Strings.TabDisplay, Strings.TabSettings);
            }

            _sliders[0].Label = Strings.Brightness;
            _sliders[1].Label = Strings.Contrast;
            _sliders[2].Label = Strings.Backlight;
            _sliders[3].Label = Strings.Red;
            _sliders[4].Label = Strings.Green;
            _sliders[5].Label = Strings.Blue;
            _temperature.Label = Strings.ColorTemperature;
            _colorHeader.Title = Strings.Color;
            _touchNotice.Text = Strings.BannerTouchMapping;
            _touchNotice.ActionButton!.Text = Strings.Adjust;
            _statusLine.ApplyButton.Text = Strings.Apply;
        }

        private void ApplyThemeColors()
        {
            BackColor = UiTheme.Current.WindowBack;
            UiTheme.ApplyFrame(this);
            Invalidate(true);
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            ApplyThemeColors();
        }

        private void OnModelChanged(object? sender, EventArgs e)
        {
            if (ReferenceEquals(sender, _devices) && _tabs.SelectedIndex == TabDiagnostics)
            {
                _diagnosticsPage.RefreshText();
            }

            UpdateView();
        }

        private void UpdateView()
        {
            EdgeController? device = _devices.Current;
            DeviceState state = _devices.State;
            bool ready = state == DeviceState.Ready && device?.Settings is not null;
            DevicePower? power = ready ? _power.Current : null;
            PowerState powerState = power?.State ?? PowerState.Unknown;
            bool off = powerState == PowerState.Off;
            bool noDisplay = powerState == PowerState.NoDisplay;

            // Display settings can be adjusted only while the screen is on and shows a picture.
            bool adjustable = ready && !off && !noDisplay;

            _header.Dot = !ready ? StatusDot.NotConnected : off || noDisplay ? StatusDot.Off : StatusDot.On;

            // The switch shows the state read back from the hardware and can only be used when that state is known.
            _header.PowerSwitch.Enabled = power is not null && power.CanChange;
            if (power is null || !power.IsBusy)
            {
                _header.PowerSwitch.Checked = ready && !off && !noDisplay;
            }

            bool settingsTab = _tabs.SelectedIndex == TabSettings;
            bool diagnosticsTab = _tabs.SelectedIndex == TabDiagnostics;
            bool displayTab = !settingsTab && !diagnosticsTab;
            int innerWidth = TargetWidth() - LogicalToDeviceUnits(UiFonts.ScaleLogical(20));
            int pageHeight = _displayPage.GetPreferredSize(new Size(innerWidth, 0)).Height;
            _statusPanel.MinimumContentHeight = pageHeight;

            // The Settings page has its own height; the window grows or shrinks upward when switching pages.

            if (!ready)
            {
                SetStatusContent(state, _devices.Error);
            }
            else if (off)
            {
                _panelAction = PanelAction.TurnOn;
                _statusPanel.SetContent(Strings.PanelOffTitle, Strings.PanelOffText, Strings.PanelOffButton);
                _statusPanel.ActionButton.Enabled = power!.CanChange;
            }
            else if (noDisplay)
            {
                // No picture signal: only an explanation; the screen comes back by itself when the cable is connected.
                _panelAction = PanelAction.Retry;
                _statusPanel.SetContent(Strings.PanelNoDisplayTitle, Strings.PanelNoDisplayText, string.Empty, Strings.PanelNoDisplayChecks);
            }

            _settingsPage.RefreshFromSettings();

            string notice = NoticeText(ready, powerState);
            if (!string.Equals(_notice.Text, notice, StringComparison.Ordinal))
            {
                _notice.Text = notice;
            }

            _root.SetShown(_notice, displayTab && notice.Length > 0);

            // Only when Windows has a record that maps the touch screen to another monitor.
            _root.SetShown(_touchNotice, displayTab && ready && _gestures.TouchMapping == TouchMappingState.OtherMonitor);
            _root.SetShown(_settingsPage, settingsTab);
            _root.SetShown(_diagnosticsPage, diagnosticsTab);
            _root.SetShown(_displayPage, displayTab && adjustable);
            _root.SetShown(_statusPanel, displayTab && !adjustable);

            DisplaySettings? values = _scheduler.ShownValues;
            foreach (SliderRow slider in _sliders)
            {
                slider.Enabled = adjustable;
                if (values is not null && !slider.IsDragging)
                {
                    slider.Value = values.Get((DisplaySetting)slider.Tag);
                }
            }

            UpdateTemperature(values, adjustable);
            _colorHeader.Summary = values is null
                ? string.Empty
                : string.Format(CultureInfo.CurrentCulture, "{0} · {1} · {2}", values.Red, values.Green, values.Blue);
            _presetBar.Refresh(adjustable);

            UpdateStatusLine(adjustable, power);
            _root.PerformLayout();
            LayoutWindow();
        }

        private void UpdateTemperature(DisplaySettings? values, bool adjustable)
        {
            _temperature.Enabled = adjustable;
            if (values is null)
            {
                return;
            }

            bool known = true;
            int kelvin = _chosenKelvin;
            if (kelvin == 0 || !ColorTemperature.Apply(values, kelvin).Equals(values))
            {
                known = ColorTemperature.TryEstimate(values, out kelvin);
                _chosenKelvin = 0;
            }

            _temperature.HasValue = known;
            if (!_temperature.IsDragging)
            {
                _temperature.Value = TemperatureScale.ToStep(kelvin);
            }

            _temperature.Description = known ? DescribeTemperature(kelvin) : Strings.TemperatureCustom;
        }

        private static string DescribeTemperature(int kelvin)
        {
            string text = string.Format(CultureInfo.CurrentCulture, Strings.TemperatureAbout, kelvin);
            string? name = kelvin switch
            {
                2700 => Strings.TemperatureWarm,
                4000 => Strings.TemperatureNeutral,
                5000 => Strings.TemperaturePrint,
                6500 => Strings.TemperatureScreen,
                10000 => Strings.TemperatureCool,
                _ => null,
            };
            return name is null ? text : text + " · " + name;
        }

        private void OnTemperatureChanged(object? sender, EventArgs e)
        {
            DisplaySettings? values = _scheduler.ShownValues;
            if (values is not null)
            {
                _chosenKelvin = TemperatureScale.ToKelvin(_temperature.Value);
                _scheduler.SetAll(ColorTemperature.Apply(values, _chosenKelvin));
                ShowTemperatureTip();
            }
        }

        private void OnTemperatureMouseUp(object? sender, MouseEventArgs e)
        {
            if (!_temperature.ClientRectangle.Contains(e.Location))
            {
                _temperatureTip.Hide(_temperature);
            }
        }

        private void ShowTemperatureTip()
        {
            if (_temperature.Enabled && _temperature.Description.Length > 0)
            {
                // Centered above the thumb, so it does not cover the slider.
                int width = TextRenderer.MeasureText(_temperature.Description, SystemFonts.StatusFont).Width;
                _temperatureTip.Show(_temperature.Description, _temperature, _temperature.ThumbCenter - (width / 2), -_temperature.Height, TemperatureTipMs);
            }
        }

        private void HideTemperatureTip()
        {
            if (!_temperature.IsDragging)
            {
                _temperatureTip.Hide(_temperature);
            }
        }

        private string NoticeText(bool ready, PowerState powerState)
        {
            // More than one unit: only #1 is controlled until multi-device support is verified.
            var lines = new List<string>();
            if (_devices.UncontrolledCount > 0)
            {
                lines.Add(Strings.MultiText);
            }

            if (ready && powerState == PowerState.Unavailable)
            {
                lines.Add(Strings.PowerUnavailableText);
            }
            else if (ready && powerState == PowerState.NotPaired)
            {
                lines.Add(Strings.PowerUnpairedText);
            }

            return string.Join(Environment.NewLine, lines);
        }

        private void SetStatusContent(DeviceState state, DeviceError error)
        {
            // iCUE is mentioned only when access failed while it was running.
            bool icue = _devices.IcueSuspected;
            _panelAction = PanelAction.Retry;
            _statusPanel.ActionButton.Enabled = true;
            switch (state)
            {
                case DeviceState.Connecting:
                    _statusPanel.SetContent(Strings.PanelConnectingTitle, string.Empty, string.Empty);
                    break;
                case DeviceState.Error when error == DeviceError.MultipleDevices:
                    _statusPanel.SetContent(Strings.MultiTitle, Strings.MultiText, Strings.PanelErrorButton);
                    break;
                case DeviceState.Error:
                    _statusPanel.SetContent(Strings.PanelErrorTitle, icue ? Strings.IcueBlockingText : string.Empty, Strings.PanelErrorButton);
                    break;
                default:
                    _statusPanel.SetContent(
                        Strings.PanelNotFoundTitle,
                        icue ? Strings.IcueBlockingText : Strings.PanelNotFoundText,
                        icue ? Strings.PanelErrorButton : string.Empty);
                    break;
            }
        }

        private void UpdateStatusLine(bool adjustable, DevicePower? power)
        {
            // The Settings and Diagnostics pages do not change the display, so no Apply there.
            // The (empty) line keeps its height, so the window does not jump when switching pages.
            bool settingsTab = _tabs.SelectedIndex != TabDisplay;
            bool manual = _settings.Current.ApplyMode == ApplyMode.Manual;
            _statusLine.ApplyButton.Visible = adjustable && manual && !settingsTab;
            _statusLine.ApplyButton.Enabled = _scheduler.Pending is not null && _scheduler.Status != ApplyStatus.Applying;

            if (settingsTab)
            {
                _statusLine.SetMessage(string.Empty, false);
                return;
            }

            // A failed screen power change is reported until the next successful change or read.
            if (power is not null && power.LastFailure != PowerFailure.None && !power.IsBusy)
            {
                _statusLine.SetMessage(Strings.PowerFailedText, true);
                _statusLine.PerformLayout();
                return;
            }

            if (!adjustable)
            {
                _statusLine.SetMessage(string.Empty, false);
                return;
            }

            switch (_scheduler.Status)
            {
                case ApplyStatus.Pending:
                    _statusLine.SetMessage(Strings.StatusPending, false);
                    break;
                case ApplyStatus.Applying:
                    _statusLine.SetMessage(Strings.StatusApplying, false);
                    break;
                case ApplyStatus.Applied:
                    _statusLine.SetMessage(Strings.StatusApplied, false);
                    break;
                case ApplyStatus.Failed:
                    _statusLine.SetMessage(_devices.IcueSuspected ? Strings.StatusApplyFailedIcue : Strings.StatusApplyFailed, true);
                    break;
                default:
                    _statusLine.SetMessage(Strings.StatusUpToDate, false);
                    break;
            }

            _statusLine.PerformLayout();
        }

        private void UpdateColorCard()
        {
            bool expanded = _colorHeader.Expanded;
            for (int i = 3; i < _sliders.Length; i++)
            {
                _colorCard.SetShown(_sliders[i], expanded);
            }

            _displayPage.PerformLayout();
            _root.PerformLayout();
            LayoutWindow();
        }

        private void LayoutWindow()
        {
            if (_inWindowLayout || _root is null)
            {
                return;
            }

            _inWindowLayout = true;
            try
            {
                int width = TargetWidth();
                int height = _root.GetPreferredSize(new Size(width, 0)).Height;
                _root.SetBounds(0, 0, width, height);
                var size = new Size(width, height);
                if (ClientSize != size)
                {
                    // Keep the bottom edge in place, so the window grows upward from the taskbar.
                    int bottom = Bottom;
                    ClientSize = size;
                    if (_positioned)
                    {
                        Top = bottom - Height;
                    }
                }
            }
            finally
            {
                _inWindowLayout = false;
            }
        }

        /// <summary>
        /// Returns the window's client width: at least <see cref="WindowWidth"/> for the chosen text size, wider when
        /// a row needs more room in the current language, text size, and monitor, but never wider than the work area
        /// of the screen the window is on.
        /// </summary>
        private int TargetWidth()
        {
            int minimum = LogicalToDeviceUnits(UiFonts.ScaleLogical(WindowWidth));
            if (!IsHandleCreated)
            {
                // Texts are measured on the window's device context; OnLoad lays the window out again.
                return minimum;
            }

            if (_contentWidth < 0)
            {
                AlignLabelColumns();
                _contentWidth = _root.MinimumContentWidth();
            }

            int width = Math.Max(minimum, _contentWidth);
            int frame = Width - ClientSize.Width;
            return Math.Max(minimum, Math.Min(width, Screen.FromControl(this).WorkingArea.Width - frame));
        }

        private void AlignLabelColumns()
        {
            // The slider labels and the color card title share one column, so the tracks line up in every language.
            int column = _colorHeader.MeasureTitle();
            foreach (SliderRow slider in _sliders)
            {
                column = Math.Max(column, slider.MeasureLabel());
            }

            column = Math.Max(column, _temperature.MeasureLabel());

            _colorHeader.TitleColumnWidth = column;
            foreach (SliderRow slider in _sliders)
            {
                slider.LabelColumnWidth = column;
            }

            _temperature.LabelColumnWidth = column;

            // So do the values: the temperature is the longest.
            int values = _temperature.MeasureValue();
            foreach (SliderRow slider in _sliders)
            {
                slider.SharedValueColumnWidth = values;
            }
        }

        private void PlaceNearTray()
        {
            // The notification area is on the primary screen's taskbar; open at its lower-right corner, unless that
            // screen is a XENEON EDGE that is off.
            PlaceOn(OffScreenGuard.VisibleScreen());
        }

        private void PlaceOn(Screen screen)
        {
            Rectangle area = screen.WorkingArea;
            int margin = LogicalToDeviceUnits(ScreenMargin);
            Location = new Point(
                Math.Max(area.Left, area.Right - Width - margin),
                Math.Max(area.Top, area.Bottom - Height - margin));
            _positioned = true;
        }

        /// <summary>
        /// Moves the window to a visible screen if its top edge is on a XENEON EDGE that is turned off.
        /// </summary>
        private void LeaveOffScreen()
        {
            if (!_positioned || _moving || IsDisposed)
            {
                return;
            }

            Screen? target = OffScreenGuard.FindTarget(this);
            if (target is not null)
            {
                PlaceOn(target);

                // Moving to a monitor with another DPI resizes the window afterwards; place it again with
                // its final size, so it sits in the corner of the work area.
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed)
                    {
                        PlaceOn(target);
                    }
                }));
                Activate();
            }
        }

        private void OnSliderChanged(object? sender, EventArgs e)
        {
            if (sender is SliderRow slider)
            {
                _scheduler.Set((DisplaySetting)slider.Tag, (byte)slider.Value);
            }
        }

        private async void OnPanelActionClick(object? sender, EventArgs e)
        {
            if (_panelAction == PanelAction.TurnOn)
            {
                await _power.SetCurrentAsync(true).ConfigureAwait(true);
                if (!IsDisposed)
                {
                    UpdateView();
                }

                return;
            }

            await _devices.RescanAsync().ConfigureAwait(true);
        }

        private async void OnPowerToggled(object? sender, EventArgs e)
        {
            // The switch already shows the requested state; UpdateView puts it back if the change fails.
            bool on = _header.PowerSwitch.Checked;
            await _power.SetCurrentAsync(on).ConfigureAwait(true);
            if (!IsDisposed)
            {
                UpdateView();
            }
        }

        private async void RefreshPower(bool force)
        {
            if (force)
            {
                await _power.RefreshCurrentAsync().ConfigureAwait(true);
            }
            else
            {
                await _power.RefreshCurrentIfStaleAsync().ConfigureAwait(true);
            }
        }

        private void OnPowerChanged(object? sender, EventArgs e)
        {
            if (IsDisposed)
            {
                return;
            }

            if (_tabs.SelectedIndex == TabDiagnostics)
            {
                _diagnosticsPage.RefreshText();
            }

            UpdateView();
            LeaveOffScreen();
        }

        private async void OnApplyClick(object? sender, EventArgs e)
        {
            await _scheduler.ApplyNowAsync().ConfigureAwait(true);
        }

        private void OnAdjustTouchClick(object? sender, EventArgs e)
        {
            // Opens the Windows touch mapping tool; without it, explain how to do it by hand.
            if (!_gestures.OpenTouchMappingTool() && !IsDisposed)
            {
                InfoDialog.ShowMessage(this, Strings.SetTouchMapping, Strings.TouchToolMissingText);
            }
        }

        private async void ConfirmAndClose()
        {
            if (IsDisposed)
            {
                return;
            }

            if (await ConfirmPendingChangesAsync().ConfigureAwait(true) && !IsDisposed)
            {
                CloseConfirmed();
            }
        }

        private string DescribePendingChanges()
        {
            DisplaySettings? current = _devices.Current?.Settings;
            DisplaySettings? pending = _scheduler.Pending;
            if (current is null || pending is null)
            {
                return string.Empty;
            }

            // For example "Brightness 20 → 32 · Red 150 → 140".
            var parts = new List<string>();
            foreach (DisplaySetting setting in DisplaySettings.AllSettings)
            {
                byte from = current.Get(setting);
                byte to = pending.Get(setting);
                if (from != to)
                {
                    parts.Add(string.Format(CultureInfo.CurrentCulture, "{0} {1} → {2}", SettingLabel(setting), from, to));
                }
            }

            return string.Join(" · ", parts);
        }

        private static string SettingLabel(DisplaySetting setting)
        {
            return setting switch
            {
                DisplaySetting.Brightness => Strings.Brightness,
                DisplaySetting.Contrast => Strings.Contrast,
                DisplaySetting.Backlight => Strings.Backlight,
                DisplaySetting.Red => Strings.Red,
                DisplaySetting.Green => Strings.Green,
                _ => Strings.Blue,
            };
        }

        /// <summary>
        /// What the status page button does.
        /// </summary>
        private enum PanelAction
        {
            /// <summary>Search for the device again.</summary>
            Retry = 0,

            /// <summary>Turn the screen on.</summary>
            TurnOn = 1,
        }
    }
}
