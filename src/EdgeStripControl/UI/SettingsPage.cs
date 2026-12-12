using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Localization;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI
{
    /// <summary>The Settings page of the main window: apply, gesture, and appearance cards.</summary>
    internal sealed class SettingsPage : StackPanel
    {
        // Minimum widths in logical units; the controls grow to fit their longest text.
        private const int DelayWidth = 62;
        private const int SmallChoiceWidth = 44;
        private const int LanguageWidth = 96;
        private const int TextSizeWidth = 168;
        private const int ThemeLight = 0;
        private const int ThemeDark = 1;
        private const int ThemeSystem = 2;
        private const int TextSmall = 0;
        private const int TextMedium = 1;
        private const int TextLarge = 2;

        private readonly SettingsService _settings;
        private readonly Func<WindowsTouchGestures> _readWindowsGestures;
        private readonly IStartupRegistration _startupRegistration;
        private WindowsTouchGestures _windowsGestures;
        private StartupState _startupState;

        private readonly TextLabel _autoApplyLabel;
        private readonly TextLabel _delayLabel;
        private readonly DropDownButton _delay;
        private readonly ToggleSwitch _autoApply;

        private readonly CardPanel _gestureCard;
        private readonly TextLabel _swipeLabel;
        private readonly DropDownButton _fingers;
        private readonly TextLabel _fingersLabel;
        private readonly DropDownButton _direction;
        private readonly ToggleSwitch _gesture;
        private readonly NoticeBox _gestureWarning;
        private readonly TextLabel _touchMappingLabel;
        private readonly ThemedButton _adjust;

        private readonly TextLabel _themeLabel;
        private readonly SegmentedControl _theme;
        private readonly TextLabel _languageLabel;
        private readonly DropDownButton _language;
        private readonly TextLabel _textSizeLabel;
        private readonly SegmentedControl _textSize;
        private readonly CardPanel _appearanceCard;
        private readonly TextLabel _startupLabel;
        private readonly ToggleSwitch _startup;
        private readonly NoticeBox _startupHint;

        /// <summary>Initializes a new instance of the <see cref="SettingsPage"/> class.</summary>
        /// <param name="settings">The settings that the page shows and changes.</param>
        /// <param name="readWindowsGestures">Reads the Windows "Three- and four-finger touch gestures" switch (HKCU, read-only).</param>
        /// <param name="startupRegistration">Reads and changes "Start with Windows" (HKCU Run; Windows Startup apps read-only).</param>
        public SettingsPage(SettingsService settings, Func<WindowsTouchGestures> readWindowsGestures, IStartupRegistration startupRegistration)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _readWindowsGestures = readWindowsGestures ?? throw new ArgumentNullException(nameof(readWindowsGestures));
            _startupRegistration = startupRegistration ?? throw new ArgumentNullException(nameof(startupRegistration));
            Spacing = 8;

            // Apply card.
            _autoApplyLabel = new TextLabel();
            _delayLabel = new TextLabel { Subtle = true };
            _delay = new DropDownButton { FillMenu = FillDelayMenu };
            _autoApply = new ToggleSwitch();
            _autoApply.UserToggled += OnAutoApplyToggled;
            var applyRow = new FormRow();
            applyRow.Add(_autoApplyLabel, fill: true);
            applyRow.Add(_delayLabel);
            applyRow.Add(_delay, DelayWidth);
            applyRow.Add(_autoApply);
            var applyCard = new CardPanel();
            applyCard.Controls.Add(applyRow);

            // Gesture card: the swipe that turns the screen off, the Windows gesture conflict warning, and the touch
            // mapping.
            _swipeLabel = new TextLabel();
            _fingers = new DropDownButton { FillMenu = FillFingersMenu };
            _fingersLabel = new TextLabel { Subtle = true };
            _direction = new DropDownButton { FillMenu = FillDirectionMenu };
            _gesture = new ToggleSwitch();
            _gesture.UserToggled += OnGestureToggled;
            var gestureRow = new FormRow();
            gestureRow.Add(_swipeLabel, fill: true);
            gestureRow.Add(_fingers, SmallChoiceWidth);
            gestureRow.Add(_fingersLabel);
            gestureRow.Add(_direction, SmallChoiceWidth);
            gestureRow.Add(_gesture);
            _gestureWarning = new NoticeBox();
            _touchMappingLabel = new TextLabel();
            _adjust = new ThemedButton();
            _adjust.Click += (sender, e) => AdjustTouchMappingRequested?.Invoke(this, EventArgs.Empty);
            var touchRow = new FormRow();
            touchRow.Add(_touchMappingLabel, fill: true);
            touchRow.Add(_adjust);
            _gestureCard = new CardPanel();
            _gestureCard.Controls.AddRange(new Control[] { gestureRow, _gestureWarning, touchRow });

            // Appearance and language card.
            _themeLabel = new TextLabel();
            _theme = new SegmentedControl();
            _theme.UserSelectionChanged += OnThemeChanged;
            _languageLabel = new TextLabel();
            _language = new DropDownButton { FillMenu = FillLanguageMenu };
            var themeRow = new FormRow();
            themeRow.Add(_themeLabel);
            themeRow.Add(_theme, fill: true);
            themeRow.Add(_languageLabel);
            themeRow.Add(_language, LanguageWidth);
            _textSizeLabel = new TextLabel();
            _textSize = new SegmentedControl();
            _textSize.UserSelectionChanged += OnTextSizeChanged;
            var textSizeRow = new FormRow();
            textSizeRow.Add(_textSizeLabel, fill: true);
            textSizeRow.Add(_textSize, TextSizeWidth);
            // Start with Windows: shown as on only when the Run value starts this executable and Windows has not
            // turned it off in Startup apps; then a hint says that the switch turns it back on.
            _startupLabel = new TextLabel();
            _startup = new ToggleSwitch();
            _startup.UserToggled += OnStartupToggled;
            var startupRow = new FormRow();
            startupRow.Add(_startupLabel, fill: true);
            startupRow.Add(_startup);
            _startupHint = new NoticeBox();
            _appearanceCard = new CardPanel();
            _appearanceCard.Controls.AddRange(new Control[] { themeRow, textSizeRow, startupRow, _startupHint });

            Controls.AddRange(new Control[] { applyCard, _gestureCard, _appearanceCard });
            ApplyTexts();

            // Read each time the main window opens (this page is created with it) and when the page is shown.
            _startupState = _startupRegistration.Read();
            RefreshFromSettings();
        }

        /// <summary>
        /// Raised when the user pressed "Adjust…" (the main window opens the Windows touch mapping tool).
        /// </summary>
        public event EventHandler? AdjustTouchMappingRequested;

        /// <summary>Reads the Windows "Three- and four-finger touch gestures" switch again.</summary>
        public void ReadWindowsGestureSwitch()
        {
            _windowsGestures = _readWindowsGestures();
        }

        /// <summary>
        /// Reads "Start with Windows" again (the Run value and the Windows Startup apps setting) and shows it.
        /// </summary>
        public void ReadStartup()
        {
            _startupState = _startupRegistration.Read();
            ShowStartup();
        }

        /// <summary>
        /// Shows the current settings.
        /// </summary>
        public void RefreshFromSettings()
        {
            AppSettings current = _settings.Current;
            bool auto = current.ApplyMode == ApplyMode.Auto;
            _autoApply.Checked = auto;
            _delay.Enabled = auto;
            _delay.Text = DelayText(current.ApplyDelayMs);

            GestureSettings gestures = current.Gestures;
            _gesture.Checked = gestures.Enabled;
            _fingers.Enabled = gestures.Enabled;
            _direction.Enabled = gestures.Enabled;
            _fingers.Text = gestures.Fingers.ToString(CultureInfo.CurrentCulture);
            _direction.Text = DirectionText(gestures.Direction);
            _gestureCard.SetShown(_gestureWarning, GestureConflictCheck.ShouldWarn(gestures, _windowsGestures));

            _theme.SelectedIndex = current.Theme switch
            {
                ThemeMode.Light => ThemeLight,
                ThemeMode.Dark => ThemeDark,
                _ => ThemeSystem,
            };
            _textSize.SelectedIndex = current.TextSize switch
            {
                TextSize.Small => TextSmall,
                TextSize.Large => TextLarge,
                _ => TextMedium,
            };
            _language.Text = LanguageNames.NativeName(StringTable.Language);
            ShowStartup();
        }

        private static string DelayText(int milliseconds)
        {
            return string.Format(CultureInfo.CurrentCulture, Strings.SetDelayValue, milliseconds / 1000);
        }

        private static string DirectionText(SwipeDirection direction)
        {
            // Arrows are symbols, the same in every language.
            return direction switch
            {
                SwipeDirection.Up => "↑",
                SwipeDirection.Left => "←",
                SwipeDirection.Right => "→",
                _ => "↓",
            };
        }

        /// <summary>
        /// Shows the texts of the current language (also called after the language changed).
        /// </summary>
        public void ApplyTexts()
        {
            _autoApplyLabel.Text = Strings.SetAutoApply;
            _autoApply.AccessibleName = Strings.SetAutoApply;
            _delayLabel.Text = Strings.SetDelay;
            _delay.AccessibleName = Strings.SetDelay;
            _swipeLabel.Text = Strings.SetSwipe;
            _gesture.AccessibleName = Strings.SetSwipe;
            _fingers.AccessibleName = Strings.SetFingers;
            _fingersLabel.Text = Strings.SetFingers;
            _direction.AccessibleName = Strings.SetSwipe;
            _gestureWarning.Text = Strings.SetGestureWarning;
            _touchMappingLabel.Text = Strings.SetTouchMapping;
            _adjust.Text = Strings.Adjust;
            _themeLabel.Text = Strings.SetTheme;
            _theme.SetItems(Strings.SetThemeLight, Strings.SetThemeDark, Strings.SetThemeSystem);
            _textSizeLabel.Text = Strings.SetTextSize;
            _textSize.SetItems(Strings.SetTextSmall, Strings.SetTextMedium, Strings.SetTextLarge);
            _languageLabel.Text = Strings.SetLanguage;
            SetDropDownChoices();
            _language.AccessibleName = Strings.SetLanguage;
            _startupLabel.Text = Strings.SetStartup;
            _startup.AccessibleName = Strings.SetStartup;
            _startupHint.Text = Strings.SetStartupDisabledHint;
        }

        private void SetDropDownChoices()
        {
            // Every choice of each drop-down, so each button fits its longest choice and keeps its width.
            var delays = new List<string>();
            foreach (int delay in AppSettings.AllowedApplyDelaysMs)
            {
                delays.Add(DelayText(delay));
            }

            _delay.SetChoices(delays.ToArray());

            var fingers = new List<string>();
            for (int count = GestureSettings.MinFingers; count <= GestureSettings.MaxFingers; count++)
            {
                fingers.Add(count.ToString(CultureInfo.CurrentCulture));
            }

            _fingers.SetChoices(fingers.ToArray());
            _direction.SetChoices(
                DirectionText(SwipeDirection.Down),
                DirectionText(SwipeDirection.Up),
                DirectionText(SwipeDirection.Left),
                DirectionText(SwipeDirection.Right));

            var languages = new List<string>();
            foreach (KeyValuePair<string, string> language in LanguageNames.All)
            {
                languages.Add(language.Value);
            }

            _language.SetChoices(languages.ToArray());
        }

        private void ShowStartup()
        {
            _startup.Checked = _startupState == StartupState.On;
            _appearanceCard.SetShown(_startupHint, _startupState == StartupState.DisabledByWindows);
        }

        private void OnStartupToggled(object? sender, EventArgs e)
        {
            // Written only because the user turned the switch on or off (turning it on also lifts a Windows Startup apps
            // block); the result is read back from the registry, so the switch shows what Windows will actually do.
            _ = _startupRegistration.SetEnabled(_startup.Checked);
            ReadStartup();

            // The hint may have appeared or disappeared: the window height follows its content.
            FindForm()?.PerformLayout();
        }

        private void FillDelayMenu(ContextMenuStrip menu)
        {
            int current = _settings.Current.ApplyDelayMs;
            foreach (int delay in AppSettings.AllowedApplyDelaysMs)
            {
                int value = delay;
                ThemedMenu.AddItem(menu, DelayText(value), value == current, true, (sender, e) =>
                    _settings.Update(_settings.Current.WithApplyDelay(value)));
            }
        }

        private void FillFingersMenu(ContextMenuStrip menu)
        {
            int current = _settings.Current.Gestures.Fingers;
            for (int fingers = GestureSettings.MinFingers; fingers <= GestureSettings.MaxFingers; fingers++)
            {
                int value = fingers;
                ThemedMenu.AddItem(menu, value.ToString(CultureInfo.CurrentCulture), value == current, true, (sender, e) =>
                    UpdateGestures(_settings.Current.Gestures.WithFingers(value)));
            }
        }

        private void FillDirectionMenu(ContextMenuStrip menu)
        {
            SwipeDirection current = _settings.Current.Gestures.Direction;
            foreach (SwipeDirection direction in new[] { SwipeDirection.Down, SwipeDirection.Up, SwipeDirection.Left, SwipeDirection.Right })
            {
                SwipeDirection value = direction;
                ThemedMenu.AddItem(menu, DirectionText(value), value == current, true, (sender, e) =>
                    UpdateGestures(_settings.Current.Gestures.WithDirection(value)));
            }
        }

        private void FillLanguageMenu(ContextMenuStrip menu)
        {
            foreach (string code in LanguageNames.Available)
            {
                // Saved after the menu has closed; the tray context then switches every open window and menu to the
                // new language.
                string value = code;
                ThemedMenu.AddItem(menu, LanguageNames.NativeName(value), string.Equals(value, StringTable.Language, StringComparison.Ordinal), true, (sender, e) =>
                    BeginInvoke(new Action(() => _settings.Update(_settings.Current.WithLanguage(value)))));
            }
        }

        private void OnAutoApplyToggled(object? sender, EventArgs e)
        {
            _settings.Update(_settings.Current.WithApplyMode(_autoApply.Checked ? ApplyMode.Auto : ApplyMode.Manual));
        }

        private void OnGestureToggled(object? sender, EventArgs e)
        {
            UpdateGestures(_settings.Current.Gestures.WithEnabled(_gesture.Checked));
        }

        private void UpdateGestures(GestureSettings gestures)
        {
            // The Windows switch may have changed since the page was shown; read it before the warning is updated.
            ReadWindowsGestureSwitch();
            _settings.Update(_settings.Current.WithGestures(gestures));
        }

        private void OnTextSizeChanged(object? sender, EventArgs e)
        {
            TextSize size = _textSize.SelectedIndex switch
            {
                TextSmall => TextSize.Small,
                TextLarge => TextSize.Large,
                _ => TextSize.Medium,
            };

            // Applied after this click has been handled: the whole window is laid out again.
            BeginInvoke(new Action(() => _settings.Update(_settings.Current.WithTextSize(size))));
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            ThemeMode mode = _theme.SelectedIndex switch
            {
                ThemeLight => ThemeMode.Light,
                ThemeDark => ThemeMode.Dark,
                _ => ThemeMode.System,
            };
            _settings.Update(_settings.Current.WithTheme(mode));
        }
    }
}
