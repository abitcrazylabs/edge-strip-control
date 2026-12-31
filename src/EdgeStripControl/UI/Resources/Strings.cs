using EdgeStripControl.UI.Localization;

namespace EdgeStripControl.UI.Resources
{
    /// <summary>Typed access to the user-facing texts in <c>Strings*.resx</c>.</summary>
    internal static class Strings
    {
        /// <summary>Gets the text "EdgeStripControl".</summary>
        public static string AppName => StringTable.Get(nameof(AppName));

        /// <summary>Gets the text "EdgeStripControl · Not connected".</summary>
        public static string TrayStatusNotConnected => StringTable.Get(nameof(TrayStatusNotConnected));

        /// <summary>Gets the text "Quit".</summary>
        public static string TrayQuit => StringTable.Get(nameof(TrayQuit));

        /// <summary>Gets the text "The settings file couldn't be read. It was saved as settings.bad.json and default setti...".</summary>
        public static string SettingsRecoveredText => StringTable.Get(nameof(SettingsRecoveredText));

        /// <summary>Gets the text "The settings file was created by a newer version. Default settings are used and the fil...".</summary>
        public static string SettingsNewerVersionText => StringTable.Get(nameof(SettingsNewerVersionText));

        /// <summary>Gets the text "The settings folder couldn't be accessed. Default settings are used and changes won't b...".</summary>
        public static string SettingsUnavailableText => StringTable.Get(nameof(SettingsUnavailableText));

        /// <summary>Gets the text "EdgeStripControl.exe.config was restored. If text looks blurry, restart EdgeStripControl.".</summary>
        public static string AppConfigCreatedText => StringTable.Get(nameof(AppConfigCreatedText));

        /// <summary>Gets the text "Put EdgeStripControl.exe.config in the same folder as EdgeStripControl.exe. Without it, t...".</summary>
        public static string AppConfigMissingText => StringTable.Get(nameof(AppConfigMissingText));

        /// <summary>Gets the text "An unexpected error occurred. If it happens again, restart EdgeStripControl.".</summary>
        public static string UnexpectedErrorText => StringTable.Get(nameof(UnexpectedErrorText));

        /// <summary>Gets the text "EdgeStripControl · Connected".</summary>
        public static string TrayStatusConnected => StringTable.Get(nameof(TrayStatusConnected));

        /// <summary>Gets the text "EdgeStripControl · Connecting…".</summary>
        public static string TrayStatusConnecting => StringTable.Get(nameof(TrayStatusConnecting));

        /// <summary>Gets the text "EdgeStripControl · Device error".</summary>
        public static string TrayStatusError => StringTable.Get(nameof(TrayStatusError));


        /// <summary>Gets the text "Read again".</summary>
        public static string DiagReadAgain => StringTable.Get(nameof(DiagReadAgain));

        /// <summary>Gets the text "Run self-check".</summary>
        public static string DiagSelfCheck => StringTable.Get(nameof(DiagSelfCheck));

        /// <summary>Gets the text "Copy to clipboard".</summary>
        public static string DiagCopy => StringTable.Get(nameof(DiagCopy));

        /// <summary>Gets the text "Events and packets (recorded while the Diagnostics tab is open):".</summary>
        public static string DiagLogHeader => StringTable.Get(nameof(DiagLogHeader));

        /// <summary>Gets the text "State: {0}".</summary>
        public static string DiagState => StringTable.Get(nameof(DiagState));

        /// <summary>Gets the text "{0} — {1}".</summary>
        public static string DiagStateWithError => StringTable.Get(nameof(DiagStateWithError));

        /// <summary>Gets the text "Last read: {0}".</summary>
        public static string DiagLastRead => StringTable.Get(nameof(DiagLastRead));

        /// <summary>Gets the text "Firmware: {0}".</summary>
        public static string DiagFirmware => StringTable.Get(nameof(DiagFirmware));

        /// <summary>Gets the text "Display: brightness {0}, contrast {1}, backlight {2}, red {3}, green {4}, blue {5}".</summary>
        public static string DiagSettings => StringTable.Get(nameof(DiagSettings));

        /// <summary>Gets the text "Display: {0}".</summary>
        public static string DiagSettingsNone => StringTable.Get(nameof(DiagSettingsNone));

        /// <summary>Gets the text "  (Unconfirmed: the reading looked like a device that is not ready and could not be con...".</summary>
        public static string DiagSettingsUnconfirmed => StringTable.Get(nameof(DiagSettingsUnconfirmed));

        /// <summary>Gets the text "Control channel: {0} found, {1} rejected".</summary>
        public static string DiagControl => StringTable.Get(nameof(DiagControl));

        /// <summary>Gets the text "  PID 0x{0:X4}, usage page 0x{1:X4}, usage 0x{2:X2}, input {3} bytes, output {4} bytes".</summary>
        public static string DiagControlDetail => StringTable.Get(nameof(DiagControlDetail));

        /// <summary>Gets the text "  Path: {0}".</summary>
        public static string DiagControlPath => StringTable.Get(nameof(DiagControlPath));

        /// <summary>Gets the text "Touch screens: {0} found; paired by: {1}; same container: {2}; same USB hub: {3}".</summary>
        public static string DiagTouch => StringTable.Get(nameof(DiagTouch));

        /// <summary>Gets the text "  Paired touch screen: VID 0x{0:X4}, PID 0x{1:X4}".</summary>
        public static string DiagTouchDevice => StringTable.Get(nameof(DiagTouchDevice));

        /// <summary>Gets the text "Monitors: {0} active; EDGE monitor paired by: {1}".</summary>
        public static string DiagMonitors => StringTable.Get(nameof(DiagMonitors));

        /// <summary>Gets the text "  {0} {1}  "{2}"  EDID {3} 0x{4:X4}  {5}×{6}  same container: {7}".</summary>
        public static string DiagMonitorLine => StringTable.Get(nameof(DiagMonitorLine));

        /// <summary>Gets the text "Self-check: {0} passed, {1} failed {2}".</summary>
        public static string DiagSelfCheckResult => StringTable.Get(nameof(DiagSelfCheckResult));

        /// <summary>Gets the text "n/a".</summary>
        public static string DiagNotAvailable => StringTable.Get(nameof(DiagNotAvailable));

        /// <summary>Gets the text "yes".</summary>
        public static string DiagYes => StringTable.Get(nameof(DiagYes));

        /// <summary>Gets the text "no".</summary>
        public static string DiagNo => StringTable.Get(nameof(DiagNo));

        /// <summary>Gets the text "Not found".</summary>
        public static string StateNotFound => StringTable.Get(nameof(StateNotFound));

        /// <summary>Gets the text "Connecting".</summary>
        public static string StateConnecting => StringTable.Get(nameof(StateConnecting));

        /// <summary>Gets the text "Ready".</summary>
        public static string StateReady => StringTable.Get(nameof(StateReady));

        /// <summary>Gets the text "Error".</summary>
        public static string StateError => StringTable.Get(nameof(StateError));

        /// <summary>Gets the text "Disconnected".</summary>
        public static string StateDisconnected => StringTable.Get(nameof(StateDisconnected));

        /// <summary>Gets the text "more than one XENEON EDGE found (only #1 is controlled)".</summary>
        public static string ErrorMultipleDevices => StringTable.Get(nameof(ErrorMultipleDevices));

        /// <summary>Gets the text "the control channel could not be opened (another program may be using it)".</summary>
        public static string ErrorOpenFailed => StringTable.Get(nameof(ErrorOpenFailed));

        /// <summary>Gets the text "the device did not respond".</summary>
        public static string ErrorNoResponse => StringTable.Get(nameof(ErrorNoResponse));

        /// <summary>Gets the text "the device response was invalid".</summary>
        public static string ErrorInvalidResponse => StringTable.Get(nameof(ErrorInvalidResponse));

        /// <summary>Gets the text "a request was blocked by the safety check".</summary>
        public static string ErrorRequestRejected => StringTable.Get(nameof(ErrorRequestRejected));

        /// <summary>Gets the text "not found".</summary>
        public static string PairingNone => StringTable.Get(nameof(PairingNone));

        /// <summary>Gets the text "container ID".</summary>
        public static string PairingContainerId => StringTable.Get(nameof(PairingContainerId));

        /// <summary>Gets the text "USB hub".</summary>
        public static string PairingUsbHub => StringTable.Get(nameof(PairingUsbHub));

        /// <summary>Gets the text "native resolution (provisional)".</summary>
        public static string PairingNativeResolution => StringTable.Get(nameof(PairingNativeResolution));

        /// <summary>Gets the text "TX".</summary>
        public static string KindPacketSent => StringTable.Get(nameof(KindPacketSent));

        /// <summary>Gets the text "RX".</summary>
        public static string KindPacketReceived => StringTable.Get(nameof(KindPacketReceived));

        /// <summary>Gets the text "RX skipped".</summary>
        public static string KindPacketSkipped => StringTable.Get(nameof(KindPacketSkipped));

        /// <summary>Gets the text "Blocked request".</summary>
        public static string KindRequestRejected => StringTable.Get(nameof(KindRequestRejected));

        /// <summary>Gets the text "Read timeout, attempt".</summary>
        public static string KindReadTimeout => StringTable.Get(nameof(KindReadTimeout));

        /// <summary>Gets the text "Suspicious reading, reading again".</summary>
        public static string KindSuspiciousReading => StringTable.Get(nameof(KindSuspiciousReading));

        /// <summary>Gets the text "Invalid response".</summary>
        public static string KindInvalidResponse => StringTable.Get(nameof(KindInvalidResponse));

        /// <summary>Gets the text "Discovery".</summary>
        public static string KindDiscoveryCompleted => StringTable.Get(nameof(KindDiscoveryCompleted));

        /// <summary>Gets the text "State".</summary>
        public static string KindStateChanged => StringTable.Get(nameof(KindStateChanged));

        /// <summary>Gets the text "Device arrived".</summary>
        public static string KindDeviceArrived => StringTable.Get(nameof(KindDeviceArrived));

        /// <summary>Gets the text "Device removed".</summary>
        public static string KindDeviceRemoved => StringTable.Get(nameof(KindDeviceRemoved));

        /// <summary>Gets the text "I/O error".</summary>
        public static string KindIoError => StringTable.Get(nameof(KindIoError));

        /// <summary>Gets the text "Open EdgeStripControl".</summary>
        public static string TrayOpen => StringTable.Get(nameof(TrayOpen));

        /// <summary>Gets the text "XENEON EDGE".</summary>
        public static string DeviceName => StringTable.Get(nameof(DeviceName));

        /// <summary>Gets the text "Power".</summary>
        public static string Power => StringTable.Get(nameof(Power));

        /// <summary>Gets the text "Display".</summary>
        public static string TabDisplay => StringTable.Get(nameof(TabDisplay));

        /// <summary>Gets the text "Settings".</summary>
        public static string TabSettings => StringTable.Get(nameof(TabSettings));

        /// <summary>Gets the text "Up to date".</summary>
        public static string StatusUpToDate => StringTable.Get(nameof(StatusUpToDate));

        /// <summary>Gets the text "Applying…".</summary>
        public static string StatusApplying => StringTable.Get(nameof(StatusApplying));

        /// <summary>Gets the text "Applied".</summary>
        public static string StatusApplied => StringTable.Get(nameof(StatusApplied));

        /// <summary>Gets the text "Changes not applied".</summary>
        public static string StatusPending => StringTable.Get(nameof(StatusPending));

        /// <summary>Gets the text "Couldn't apply the change. The screen keeps its previous settings.".</summary>
        public static string StatusApplyFailed => StringTable.Get(nameof(StatusApplyFailed));

        /// <summary>Gets the text "Apply".</summary>
        public static string Apply => StringTable.Get(nameof(Apply));

        /// <summary>Gets the text "Brightness".</summary>
        public static string Brightness => StringTable.Get(nameof(Brightness));

        /// <summary>Gets the text "Contrast".</summary>
        public static string Contrast => StringTable.Get(nameof(Contrast));

        /// <summary>Gets the text "Backlight".</summary>
        public static string Backlight => StringTable.Get(nameof(Backlight));

        /// <summary>Gets the text "Color temp.".</summary>
        public static string ColorTemperature => StringTable.Get(nameof(ColorTemperature));

        /// <summary>Gets the text "About {0}K".</summary>
        public static string TemperatureAbout => StringTable.Get(nameof(TemperatureAbout));

        /// <summary>Gets the text "Custom color".</summary>
        public static string TemperatureCustom => StringTable.Get(nameof(TemperatureCustom));

        /// <summary>Gets the text "Warm white".</summary>
        public static string TemperatureWarm => StringTable.Get(nameof(TemperatureWarm));

        /// <summary>Gets the text "Neutral white".</summary>
        public static string TemperatureNeutral => StringTable.Get(nameof(TemperatureNeutral));

        /// <summary>Gets the text "Print (D50)".</summary>
        public static string TemperaturePrint => StringTable.Get(nameof(TemperaturePrint));

        /// <summary>Gets the text "Standard (D65)".</summary>
        public static string TemperatureScreen => StringTable.Get(nameof(TemperatureScreen));

        /// <summary>Gets the text "Cool white".</summary>
        public static string TemperatureCool => StringTable.Get(nameof(TemperatureCool));

        /// <summary>Gets the text "Color".</summary>
        public static string Color => StringTable.Get(nameof(Color));

        /// <summary>Gets the text "Red".</summary>
        public static string Red => StringTable.Get(nameof(Red));

        /// <summary>Gets the text "Green".</summary>
        public static string Green => StringTable.Get(nameof(Green));

        /// <summary>Gets the text "Blue".</summary>
        public static string Blue => StringTable.Get(nameof(Blue));

        /// <summary>Gets the text "XENEON EDGE not found".</summary>
        public static string PanelNotFoundTitle => StringTable.Get(nameof(PanelNotFoundTitle));

        /// <summary>Gets the text "Connect the XENEON EDGE with USB. It's detected automatically.".</summary>
        public static string PanelNotFoundText => StringTable.Get(nameof(PanelNotFoundText));

        /// <summary>Gets the text "Connecting…".</summary>
        public static string PanelConnectingTitle => StringTable.Get(nameof(PanelConnectingTitle));

        /// <summary>Gets the text "Can't communicate with XENEON EDGE".</summary>
        public static string PanelErrorTitle => StringTable.Get(nameof(PanelErrorTitle));

        /// <summary>Gets the text "Retry".</summary>
        public static string PanelErrorButton => StringTable.Get(nameof(PanelErrorButton));

        /// <summary>Gets the text "More than one EDGE".</summary>
        public static string MultiTitle => StringTable.Get(nameof(MultiTitle));

        /// <summary>Gets the text "More than one XENEON EDGE is connected. This version controls only the first one (#1).".</summary>
        public static string MultiText => StringTable.Get(nameof(MultiText));

        /// <summary>Gets the text "Device: #{0}, ID {1}…, serial number reported: {2}".</summary>
        public static string DiagDevice => StringTable.Get(nameof(DiagDevice));

        /// <summary>Gets the text "Can't access the XENEON EDGE. iCUE is running and may be using it. Close iCUE, then retry.".</summary>
        public static string IcueBlockingText => StringTable.Get(nameof(IcueBlockingText));

        /// <summary>Gets the text "Couldn't apply the change. iCUE is running and may be using the XENEON EDGE; close iCUE...".</summary>
        public static string StatusApplyFailedIcue => StringTable.Get(nameof(StatusApplyFailedIcue));

        /// <summary>Gets the text "iCUE is running".</summary>
        public static string NoticeIcueTitle => StringTable.Get(nameof(NoticeIcueTitle));

        /// <summary>Gets the text "Preset".</summary>
        public static string Preset => StringTable.Get(nameof(Preset));

        /// <summary>Gets the text "Custom".</summary>
        public static string PresetCustom => StringTable.Get(nameof(PresetCustom));

        /// <summary>Gets the text "My initial values".</summary>
        public static string PresetInitial => StringTable.Get(nameof(PresetInitial));

        /// <summary>Gets the text "Factory default".</summary>
        public static string PresetNameDefault => StringTable.Get(nameof(PresetNameDefault));

        /// <summary>Gets the text "Vivid".</summary>
        public static string PresetNameVivid => StringTable.Get(nameof(PresetNameVivid));

        /// <summary>Gets the text "Cinema".</summary>
        public static string PresetNameCinema => StringTable.Get(nameof(PresetNameCinema));

        /// <summary>Gets the text "Documents".</summary>
        public static string PresetNameOffice => StringTable.Get(nameof(PresetNameOffice));

        /// <summary>Gets the text "Low blue light".</summary>
        public static string PresetNameLowBlue => StringTable.Get(nameof(PresetNameLowBlue));

        /// <summary>Gets the text "Evening comfort".</summary>
        public static string PresetNameEvening => StringTable.Get(nameof(PresetNameEvening));

        /// <summary>Gets the text "Cool and clear".</summary>
        public static string PresetNameCool => StringTable.Get(nameof(PresetNameCool));

        /// <summary>Gets the text "Low-light panel".</summary>
        public static string PresetNameLowLight => StringTable.Get(nameof(PresetNameLowLight));

        /// <summary>Gets the text "Save as preset".</summary>
        public static string PresetSaveTooltip => StringTable.Get(nameof(PresetSaveTooltip));

        /// <summary>Gets the text "More".</summary>
        public static string PresetMoreTooltip => StringTable.Get(nameof(PresetMoreTooltip));

        /// <summary>Gets the text "Rename…".</summary>
        public static string PresetRename => StringTable.Get(nameof(PresetRename));

        /// <summary>Gets the text "Delete".</summary>
        public static string PresetDelete => StringTable.Get(nameof(PresetDelete));

        /// <summary>Gets the text "Built-in presets can't be changed".</summary>
        public static string PresetBuiltInLocked => StringTable.Get(nameof(PresetBuiltInLocked));

        /// <summary>Gets the text "You can save up to {0} presets. Delete one to save a new one.".</summary>
        public static string PresetLimit => StringTable.Get(nameof(PresetLimit));

        /// <summary>Gets the text "Apply automatically".</summary>
        public static string SetAutoApply => StringTable.Get(nameof(SetAutoApply));

        /// <summary>Gets the text "Delay".</summary>
        public static string SetDelay => StringTable.Get(nameof(SetDelay));

        /// <summary>Gets the text "{0} s".</summary>
        public static string SetDelayValue => StringTable.Get(nameof(SetDelayValue));

        /// <summary>Gets the text "Swipe to turn screen off".</summary>
        public static string SetSwipe => StringTable.Get(nameof(SetSwipe));

        /// <summary>Gets the text "fingers".</summary>
        public static string SetFingers => StringTable.Get(nameof(SetFingers));

        /// <summary>Gets the text "Windows may also use 3- and 4-finger swipes. Choose 5 fingers, or turn off "Three- and four-finger...".</summary>
        public static string SetGestureWarning => StringTable.Get(nameof(SetGestureWarning));

        /// <summary>Gets the text "Touch mapping".</summary>
        public static string SetTouchMapping => StringTable.Get(nameof(SetTouchMapping));

        /// <summary>Gets the text "Adjust…".</summary>
        public static string Adjust => StringTable.Get(nameof(Adjust));

        /// <summary>Gets the text "Theme".</summary>
        public static string SetTheme => StringTable.Get(nameof(SetTheme));

        /// <summary>Gets the text "Light".</summary>
        public static string SetThemeLight => StringTable.Get(nameof(SetThemeLight));

        /// <summary>Gets the text "Dark".</summary>
        public static string SetThemeDark => StringTable.Get(nameof(SetThemeDark));

        /// <summary>Gets the text "System".</summary>
        public static string SetThemeSystem => StringTable.Get(nameof(SetThemeSystem));

        /// <summary>Gets the text "Text size".</summary>
        public static string SetTextSize => StringTable.Get(nameof(SetTextSize));

        /// <summary>Gets the text "Small".</summary>
        public static string SetTextSmall => StringTable.Get(nameof(SetTextSmall));

        /// <summary>Gets the text "Medium".</summary>
        public static string SetTextMedium => StringTable.Get(nameof(SetTextMedium));

        /// <summary>Gets the text "Large".</summary>
        public static string SetTextLarge => StringTable.Get(nameof(SetTextLarge));

        /// <summary>Gets the text "Language".</summary>
        public static string SetLanguage => StringTable.Get(nameof(SetLanguage));

        /// <summary>Gets the text "Start with Windows".</summary>
        public static string SetStartup => StringTable.Get(nameof(SetStartup));

        /// <summary>Gets the text "Turned off in Windows startup apps. Turn on the switch to turn it back on.".</summary>
        public static string SetStartupDisabledHint => StringTable.Get(nameof(SetStartupDisabledHint));

        /// <summary>Gets the text "Unapplied changes".</summary>
        public static string PendingTitle => StringTable.Get(nameof(PendingTitle));

        /// <summary>Gets the text "Some changes haven't been applied to the screen.".</summary>
        public static string PendingText => StringTable.Get(nameof(PendingText));

        /// <summary>Gets the text "Discard".</summary>
        public static string Discard => StringTable.Get(nameof(Discard));

        /// <summary>Gets the text "Save preset".</summary>
        public static string SaveTitle => StringTable.Get(nameof(SaveTitle));

        /// <summary>Gets the text "Name".</summary>
        public static string SaveName => StringTable.Get(nameof(SaveName));

        /// <summary>Gets the text "Enter a name.".</summary>
        public static string SaveNameRequired => StringTable.Get(nameof(SaveNameRequired));

        /// <summary>Gets the text "Save display parameters.".</summary>
        public static string SaveHint => StringTable.Get(nameof(SaveHint));

        /// <summary>Gets the text "A preset named "{0}" already exists. Replace it?".</summary>
        public static string SaveReplace => StringTable.Get(nameof(SaveReplace));

        /// <summary>Gets the text "Replace".</summary>
        public static string Replace => StringTable.Get(nameof(Replace));

        /// <summary>Gets the text "Rename preset".</summary>
        public static string RenameTitle => StringTable.Get(nameof(RenameTitle));

        /// <summary>Gets the text "Delete the preset "{0}"?".</summary>
        public static string DeleteConfirm => StringTable.Get(nameof(DeleteConfirm));

        /// <summary>Gets the text "Cancel".</summary>
        public static string Cancel => StringTable.Get(nameof(Cancel));

        /// <summary>Gets the text "Save".</summary>
        public static string Save => StringTable.Get(nameof(Save));

        /// <summary>Gets the text "OK".</summary>
        public static string Ok => StringTable.Get(nameof(Ok));

        /// <summary>Gets the text "Retry connection".</summary>
        public static string TrayRetry => StringTable.Get(nameof(TrayRetry));

        /// <summary>Gets the text "Turn screen off".</summary>
        public static string TrayScreenOff => StringTable.Get(nameof(TrayScreenOff));

        /// <summary>Gets the text "Presets".</summary>
        public static string TrayPresets => StringTable.Get(nameof(TrayPresets));

        /// <summary>Gets the text "Check for updates".</summary>
        public static string TrayCheckUpdates => StringTable.Get(nameof(TrayCheckUpdates));

        /// <summary>Gets the text "About".</summary>
        public static string TrayAbout => StringTable.Get(nameof(TrayAbout));

        /// <summary>Gets the text "Diagnostics".</summary>
        public static string TabDiagnostics => StringTable.Get(nameof(TabDiagnostics));

        /// <summary>Gets the text "About".</summary>
        public static string AboutTitle => StringTable.Get(nameof(AboutTitle));

        /// <summary>Gets the text "Version {0} · MIT License".</summary>
        public static string AboutVersion => StringTable.Get(nameof(AboutVersion));

        /// <summary>Gets the text "© 2026 ABITCRAZY LABS.".</summary>
        public static string AboutCopyright => StringTable.Get(nameof(AboutCopyright));

        /// <summary>Gets the text "Not affiliated with Corsair.".</summary>
        public static string AboutNotAffiliated => StringTable.Get(nameof(AboutNotAffiliated));

        /// <summary>Gets the text "Project page".</summary>
        public static string AboutProjectPage => StringTable.Get(nameof(AboutProjectPage));

        /// <summary>Gets the text "Settings folder (delete it to remove all data)".</summary>
        public static string AboutSettingsFolder => StringTable.Get(nameof(AboutSettingsFolder));

        /// <summary>Gets the text "Copy".</summary>
        public static string CopyTooltip => StringTable.Get(nameof(CopyTooltip));

        /// <summary>Gets the text "Copied".</summary>
        public static string Copied => StringTable.Get(nameof(Copied));

        /// <summary>Gets the text "Open".</summary>
        public static string OpenTooltip => StringTable.Get(nameof(OpenTooltip));

        /// <summary>Gets the text "Check for updates".</summary>
        public static string AboutCheckUpdates => StringTable.Get(nameof(AboutCheckUpdates));

        /// <summary>Gets the text "EdgeStripControl is still running in the notification area.".</summary>
        public static string NoticeStillRunning => StringTable.Get(nameof(NoticeStillRunning));

        /// <summary>Gets the text "EdgeStripControl · Screen off".</summary>
        public static string TrayStatusScreenOff => StringTable.Get(nameof(TrayStatusScreenOff));

        /// <summary>Gets the text "EdgeStripControl · Display not detected".</summary>
        public static string TrayStatusNoDisplay => StringTable.Get(nameof(TrayStatusNoDisplay));

        /// <summary>Gets the text "Turn screen on".</summary>
        public static string TrayScreenOn => StringTable.Get(nameof(TrayScreenOn));

        /// <summary>Gets the text "XENEON EDGE is off".</summary>
        public static string PanelOffTitle => StringTable.Get(nameof(PanelOffTitle));

        /// <summary>Gets the text "Display settings can't be changed while the screen is off. Turn it on to continue.".</summary>
        public static string PanelOffText => StringTable.Get(nameof(PanelOffText));

        /// <summary>Gets the text "Turn screen on".</summary>
        public static string PanelOffButton => StringTable.Get(nameof(PanelOffButton));

        /// <summary>Gets the text "XENEON EDGE display not detected".</summary>
        public static string PanelNoDisplayTitle => StringTable.Get(nameof(PanelNoDisplayTitle));

        /// <summary>Gets the text "Check the following:".</summary>
        public static string PanelNoDisplayText => StringTable.Get(nameof(PanelNoDisplayText));

        /// <summary>Gets the list of things to check when the screen has no picture signal (one item per line).</summary>
        public static string PanelNoDisplayChecks => StringTable.Get(nameof(PanelNoDisplayChecks));

        /// <summary>Gets the text "Couldn't change the screen power. Try again.".</summary>
        public static string PowerFailedText => StringTable.Get(nameof(PowerFailedText));

        /// <summary>Gets the text "Screen power control isn't available. Check that the display cable is connected.".</summary>
        public static string PowerUnavailableText => StringTable.Get(nameof(PowerUnavailableText));

        /// <summary>Gets the text "Screen power control isn't available because the screen of #1 can't be identified.".</summary>
        public static string PowerUnpairedText => StringTable.Get(nameof(PowerUnpairedText));

        /// <summary>Gets the text "Touch isn't mapped to the XENEON EDGE screen, so touches may land on another screen.".</summary>
        public static string BannerTouchMapping => StringTable.Get(nameof(BannerTouchMapping));

        /// <summary>Gets the text "Couldn't find the Windows touch mapping tool. Open Control Panel > Tablet PC Settings...".</summary>
        public static string TouchToolMissingText => StringTable.Get(nameof(TouchToolMissingText));

        /// <summary>Gets the text "Screen power: {0} (VCP 0xD6 = {1}); monitor: {2} ({3})".</summary>
        public static string DiagPower => StringTable.Get(nameof(DiagPower));

        /// <summary>Gets the text "Last power change failed: {0}".</summary>
        public static string DiagPowerFailure => StringTable.Get(nameof(DiagPowerFailure));

        /// <summary>Gets the text "Other units connected (not controlled): {0}".</summary>
        public static string DiagUncontrolled => StringTable.Get(nameof(DiagUncontrolled));

        /// <summary>Gets the text "unknown".</summary>
        public static string PowerStateUnknown => StringTable.Get(nameof(PowerStateUnknown));

        /// <summary>Gets the text "on".</summary>
        public static string PowerStateOn => StringTable.Get(nameof(PowerStateOn));

        /// <summary>Gets the text "off".</summary>
        public static string PowerStateOff => StringTable.Get(nameof(PowerStateOff));

        /// <summary>Gets the text "not available".</summary>
        public static string PowerStateUnavailable => StringTable.Get(nameof(PowerStateUnavailable));

        /// <summary>Gets the text "screen not identified".</summary>
        public static string PowerStateNotPaired => StringTable.Get(nameof(PowerStateNotPaired));

        /// <summary>Gets the text "no display".</summary>
        public static string PowerStateNoDisplay => StringTable.Get(nameof(PowerStateNoDisplay));

        /// <summary>Gets the text "EDID model".</summary>
        public static string PairingEdidModel => StringTable.Get(nameof(PairingEdidModel));

        /// <summary>Gets the text "VCP value match".</summary>
        public static string PairingValueMatch => StringTable.Get(nameof(PairingValueMatch));

        /// <summary>Gets the text "DDC read".</summary>
        public static string KindDdcRead => StringTable.Get(nameof(KindDdcRead));

        /// <summary>Gets the text "DDC write".</summary>
        public static string KindDdcWrite => StringTable.Get(nameof(KindDdcWrite));

        /// <summary>Gets the text "DDC failed".</summary>
        public static string KindDdcFailed => StringTable.Get(nameof(KindDdcFailed));

        /// <summary>Gets the text "Power state".</summary>
        public static string KindPowerChanged => StringTable.Get(nameof(KindPowerChanged));

        /// <summary>Gets the text "Swipe gesture setting: on: {0}; {1} fingers; {2}".</summary>
        public static string DiagGestureSetting => StringTable.Get(nameof(DiagGestureSetting));

        /// <summary>Gets the text "Windows three- and four-finger touch gestures: {0}".</summary>
        public static string DiagWindowsGestures => StringTable.Get(nameof(DiagWindowsGestures));

        /// <summary>Gets the text "Last gesture action: {0}; picture rotation: {1}".</summary>
        public static string DiagGestureAction => StringTable.Get(nameof(DiagGestureAction));

        /// <summary>Gets the text "Touch mapping (Windows): {0}; monitor path: {1}".</summary>
        public static string DiagTouchMapping => StringTable.Get(nameof(DiagTouchMapping));

        /// <summary>Gets the text "Start with Windows: {0}".</summary>
        public static string DiagStartup => StringTable.Get(nameof(DiagStartup));

        /// <summary>Gets the text "Windows power events (display notifications registered: {0}; last {1}):".</summary>
        public static string DiagSystemPower => StringTable.Get(nameof(DiagSystemPower));

        /// <summary>Gets the text "Last wake-up handling: {0}".</summary>
        public static string DiagWakeUp => StringTable.Get(nameof(DiagWakeUp));

        /// <summary>Gets the text "Touch input: {0}; EDGE touch reports: {1}; other touch screens (ignored): {2}; unreadable: {3}; last EDGE report: {4}".</summary>
        public static string DiagTouchInput => StringTable.Get(nameof(DiagTouchInput));

        /// <summary>Gets the text "  Touch report layout: {0} contact slots; contact count field: {1}".</summary>
        public static string DiagTouchLayout => StringTable.Get(nameof(DiagTouchLayout));

        /// <summary>Gets the text "Last touch sequence: {0}".</summary>
        public static string DiagLastGesture => StringTable.Get(nameof(DiagLastGesture));

        /// <summary>Gets the text "  Touch screen path: {0}".</summary>
        public static string DiagTouchPath => StringTable.Get(nameof(DiagTouchPath));

        /// <summary>Gets the text "Touch input".</summary>
        public static string KindTouchInput => StringTable.Get(nameof(KindTouchInput));

        /// <summary>Gets the text "Touch sequence".</summary>
        public static string KindGesture => StringTable.Get(nameof(KindGesture));

        /// <summary>Gets the text "Windows power".</summary>
        public static string KindSystemPower => StringTable.Get(nameof(KindSystemPower));
    }
}
