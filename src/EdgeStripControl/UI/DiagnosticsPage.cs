using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Diagnostics;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI
{
    /// <summary>The read-only Diagnostics tab of the main window.</summary>
    internal sealed class DiagnosticsPage : StackPanel
    {
        private const int TextHeight = 300;

        private readonly DeviceManager _devices;
        private readonly PowerService _power;
        private readonly GestureService _gestures;
        private readonly SettingsService _settings;
        private readonly IDpiProbe _dpiProbe;
        private readonly IStartupRegistration _startupRegistration;
        private readonly SystemPowerMonitor _systemPower;
        private readonly DiagnosticsLog _log;
        private readonly TextField _text;
        private readonly ThemedButton _readAgainButton;
        private readonly ThemedButton _selfCheckButton;
        private readonly ThemedButton _copyButton;
        private SelfCheckResult? _selfCheck;
        private bool _active;

        /// <summary>Initializes a new instance of the <see cref="DiagnosticsPage"/> class.</summary>
        /// <param name="devices">The device manager (read only).</param>
        /// <param name="power">The screen power service (read only).</param>
        /// <param name="gestures">The gesture service (touch input counters, read only).</param>
        /// <param name="settings">The settings (read only).</param>
        /// <param name="log">The diagnostics log, enabled only while the tab exists.</param>
        /// <param name="dpiProbe">Reads DPI information (read only).</param>
        /// <param name="startupRegistration">Reads "Start with Windows" (read only here).</param>
        /// <param name="systemPower">The recorded Windows power events (read only).</param>
        public DiagnosticsPage(DeviceManager devices, PowerService power, GestureService gestures, SettingsService settings, DiagnosticsLog log, IDpiProbe dpiProbe, IStartupRegistration startupRegistration, SystemPowerMonitor systemPower)
        {
            _startupRegistration = startupRegistration ?? throw new ArgumentNullException(nameof(startupRegistration));
            _systemPower = systemPower ?? throw new ArgumentNullException(nameof(systemPower));
            _gestures = gestures ?? throw new ArgumentNullException(nameof(gestures));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _dpiProbe = dpiProbe ?? throw new ArgumentNullException(nameof(dpiProbe));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            Spacing = 8;

            _readAgainButton = new ThemedButton();
            _readAgainButton.Click += OnReadAgainClick;
            _selfCheckButton = new ThemedButton();
            _selfCheckButton.Click += OnSelfCheckClick;
            _copyButton = new ThemedButton();
            _copyButton.Click += OnCopyClick;
            var buttons = new FormRow();
            buttons.Add(_readAgainButton);
            buttons.Add(_selfCheckButton);
            buttons.Add(_copyButton);

            _text = new TextField { Multiline = true, ReadOnly = true, LogicalHeight = TextHeight };

            Controls.AddRange(new Control[] { buttons, _text });
            ApplyTexts();
        }

        /// <summary>
        /// Shows the button texts in the current language (also called after the language changed).
        /// </summary>
        public void ApplyTexts()
        {
            _readAgainButton.Text = Strings.DiagReadAgain;
            _selfCheckButton.Text = Strings.DiagSelfCheck;
            _copyButton.Text = Strings.DiagCopy;
            _text.SetAccessibleName(Strings.TabDiagnostics);
        }

        /// <summary>
        /// Starts recording events and shows the current state.
        /// </summary>
        public void Start()
        {
            if (_active)
            {
                return;
            }

            _active = true;
            _log.Enable();
            _log.EntryAdded += OnEntryAdded;
            _systemPower.Changed += OnSystemPowerChanged;
            RefreshText();
        }

        /// <summary>
        /// Stops recording and discards the recorded events (when the main window closes).
        /// </summary>
        public void Stop()
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            _log.EntryAdded -= OnEntryAdded;
            _systemPower.Changed -= OnSystemPowerChanged;
            _log.DisableAndClear();
            _selfCheck = null;
        }

        /// <summary>
        /// Rebuilds the text: the device summary, then the recorded events.
        /// </summary>
        public void RefreshText()
        {
            if (!_active)
            {
                return;
            }

            var text = new StringBuilder();
            text.Append(DiagnosticsText.BuildSummary(_devices, _power, _gestures, _settings.Current, _startupRegistration.Read(), _systemPower, _selfCheck));
            text.Append(DisplayText()).Append(Environment.NewLine);
            text.Append(Environment.NewLine);
            text.Append(Strings.DiagLogHeader).Append(Environment.NewLine);
            foreach (DiagnosticEntry entry in _log.Snapshot())
            {
                text.Append(DiagnosticsText.FormatEntry(entry)).Append(Environment.NewLine);
            }

            _text.Text = string.Empty;
            _text.AppendText(text.ToString());
        }

        /// <summary>
        /// Describes the window's monitor, DPI, and font (English, read only), to investigate text scaling on
        /// monitors with different scaling.
        /// </summary>
        private string DisplayText()
        {
            Form? form = FindForm();
            if (form is null || !form.IsHandleCreated)
            {
                return "Display: not available";
            }

            float screenDpi;
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
            {
                screenDpi = screen.DpiY;
            }

            float windowGraphicsDpi;
            using (Graphics window = form.CreateGraphics())
            {
                windowGraphicsDpi = window.DpiY;
            }

            Font font = form.Font;
            int measured = TextRenderer.MeasureText("Hg", font).Height;
            int freshMeasured;
            using (Font fresh = UiFonts.CreateWindowFont(form.DeviceDpi))
            {
                freshMeasured = TextRenderer.MeasureText("Hg", fresh).Height;
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "Display: screen={0} DeviceDpi={1} {2} GdiPlusScreenDpi={3} GdiPlusWindowDpi={4}{5}Font: {6} {7}{8} height={9} measured={10} windowFontMeasured={11} textSize={12} scale={13}",
                Screen.FromControl(form).DeviceName,
                form.DeviceDpi,
                _dpiProbe.Describe(form.Handle),
                screenDpi,
                windowGraphicsDpi,
                Environment.NewLine,
                font.Name,
                font.Size,
                font.Unit,
                font.Height,
                measured,
                freshMeasured,
                UiFonts.TextSize,
                UiFonts.Scale);
        }

        private void OnSystemPowerChanged(object? sender, EventArgs e)
        {
            // The summary lists the power events and the last wake-up handling; rebuild it.
            RefreshText();
        }

        private void OnEntryAdded(object? sender, DiagnosticEntryEventArgs e)
        {
            _text.AppendText(DiagnosticsText.FormatEntry(e.Entry) + Environment.NewLine);
        }

        private async void OnReadAgainClick(object? sender, EventArgs e)
        {
            // Read-only: reads the display values (0x0E) and the power state (VCP 0xD6) again; never writes.
            await _devices.RefreshAsync().ConfigureAwait(true);
            await _power.RefreshCurrentAsync().ConfigureAwait(true);
            RefreshText();
        }

        private void OnSelfCheckClick(object? sender, EventArgs e)
        {
            // Compares built-in examples with the encoder and the safety lists; sends nothing to the device.
            _selfCheck = ProtocolSelfCheck.Run();
            RefreshText();
        }

        private void OnCopyClick(object? sender, EventArgs e)
        {
            if (_text.Text.Length == 0)
            {
                return;
            }

            try
            {
                Clipboard.SetText(_text.Text);
            }
            catch (ExternalException)
            {
                // The clipboard is in use by another program; the user can try again.
            }
        }
    }
}
