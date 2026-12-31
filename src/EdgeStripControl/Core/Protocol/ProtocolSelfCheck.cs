using System;
using System.Collections.Generic;
using System.Text;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Gestures;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Pairing;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>
    /// Result of the built-in protocol self-check.
    /// </summary>
    internal sealed class SelfCheckResult
    {
        /// <summary>Initializes a new instance of the <see cref="SelfCheckResult"/> class.</summary>
        /// <param name="passed">Number of passed checks.</param>
        /// <param name="failedChecks">Identifiers of failed checks.</param>
        public SelfCheckResult(int passed, IReadOnlyList<string> failedChecks)
        {
            Passed = passed;
            FailedChecks = failedChecks ?? throw new ArgumentNullException(nameof(failedChecks));
        }

        /// <summary>Gets the number of passed checks.</summary>
        public int Passed { get; }

        /// <summary>Gets the identifiers of failed checks (empty when all passed).</summary>
        public IReadOnlyList<string> FailedChecks { get; }
    }

    /// <summary>
    /// Compares the protocol encoders, parsers, allow-lists, and deny-lists (HID and DDC/CI), the monitor pairing
    /// rules, the swipe gesture rules (including screen rotation and the Windows gesture conflict), the touch mapping
    /// rules, the "Start with Windows" rules, the wake-up rules, the color temperature conversion, and the rule for
    /// windows on a turned-off screen with built-in known examples.
    /// </summary>
    internal static class ProtocolSelfCheck
    {
        /// <summary>Example touch screen path.</summary>
        private const string ExampleTouchPath = @"\\?\HID#VID_27C0&PID_0859&MI_00&Col01#7&1a2b3c4d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";

        /// <summary>Example path of another touch screen (made up).</summary>
        private const string ExampleOtherTouchPath = @"\\?\HID#VID_1234&PID_5678&Col01#7&5e6f7a8b&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";

        /// <summary>Example XENEON EDGE monitor path.</summary>
        private const string ExampleEdgeMonitorPath = @"\\?\DISPLAY#CRXED00#5&2c3d4e5f&0&UID4352#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

        /// <summary>Example path of another monitor (made up).</summary>
        private const string ExampleOtherMonitorPath = @"\\?\DISPLAY#ABC1234#5&6a7b8c9d&0&UID4353#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

        /// <summary>Example executable path for the startup checks (made up).</summary>
        private const string ExampleExecutablePath = @"C:\Tools\EdgeStripControl\EdgeStripControl.exe";

        /// <summary>Example of the same program in another folder (made up).</summary>
        private const string ExampleOtherExecutablePath = @"D:\Old\EdgeStripControl.exe";

        /// <summary>
        /// Runs all checks.
        /// </summary>
        /// <returns>The number of passed checks and the identifiers of failed checks.</returns>
        public static SelfCheckResult Run()
        {
            var checks = new List<KeyValuePair<string, Func<bool>>>
            {
                Check("encode-read-settings", () => SameReport(HidRequests.EncodeRead(EdgeReadRequest.DisplaySettings), 0x01, 0x0E)),
                Check("encode-read-firmware", () => SameReport(HidRequests.EncodeRead(EdgeReadRequest.FirmwareVersion), 0x01, 0x09)),
                Check("allow-read-settings", () => HidRequests.Check(HidRequests.EncodeRead(EdgeReadRequest.DisplaySettings)) == RequestCheckResult.Allowed),
                Check("allow-read-firmware", () => HidRequests.Check(HidRequests.EncodeRead(EdgeReadRequest.FirmwareVersion)) == RequestCheckResult.Allowed),
                Check("deny-factory-reset", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0xFF)) == RequestCheckResult.DeniedPermanently),
                Check("encode-write-backlight", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Backlight, 50), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x00, 0x32)),
                Check("encode-write-contrast", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Contrast, 50), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x01, 0x32)),
                Check("encode-write-brightness", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Brightness, 100), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x02, 0x64)),
                Check("encode-write-red", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Red, 255), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x03, 0x01, 0xFF)),
                Check("encode-write-green", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Green, 0), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x03, 0x02, 0x00)),
                Check("encode-write-blue", () => SameReport(HidRequests.EncodeWrite(DisplaySetting.Blue, 128), 0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x03, 0x03, 0x80)),
                Check("allow-all-encoded-writes", AllEncodedWritesAllowed),
                Check("encode-write-refuses-101", () => Throws(() => HidRequests.EncodeWrite(DisplaySetting.Brightness, 101))),
                Check("reject-write-level-101", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x02, 101)) == RequestCheckResult.ValueOutOfRange),
                Check("reject-osd-key", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00)) == RequestCheckResult.NotAllowed),
                Check("reject-unknown-selector", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x03, 0x32)) == RequestCheckResult.NotAllowed),
                Check("reject-color-selector-0", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x03, 0x00, 0x32)) == RequestCheckResult.NotAllowed),
                Check("reject-write-trailing-byte", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0x02, 0x00, 0x32, 0x01)) == RequestCheckResult.UnexpectedPayload),
                Check("reject-write-header-byte", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x02, 0x02, 0x00, 0x32)) == RequestCheckResult.UnexpectedPayload),
                Check("deny-factory-reset-with-value", () => HidRequests.Check(Report(0x01, 0x0F, 0x00, 0x00, 0x00, 0x00, 0xFF, 0x01, 0x01)) == RequestCheckResult.DeniedPermanently),
                Check("reject-osd-rotation", () => HidRequests.Check(Report(0x01, 0x10, 0x00, 0x00, 0x00, 0x02, 0x00)) == RequestCheckResult.NotAllowed),
                Check("reject-read-with-payload", () => HidRequests.Check(Report(0x01, 0x0E, 0x00, 0x00, 0x00, 0x02)) == RequestCheckResult.UnexpectedPayload),
                Check("reject-short-report", () => HidRequests.Check(new byte[] { 0x01, 0x0E }) == RequestCheckResult.MalformedReport),
                Check("reject-wrong-report-id", () => HidRequests.Check(Report(0x02, 0x0E)) == RequestCheckResult.MalformedReport),
                Check("parse-settings", ParseSettingsExample),
                Check("parse-settings-length-29", () => HidResponses.ParseDisplaySettings(Report(0x01, 0x0E, 0x00, 0x00, 0x00, 29, 10, 20, 30, 1, 2, 3), out _) == ResponseParseResult.Ok),
                Check("parse-settings-bad-length", () => HidResponses.ParseDisplaySettings(Report(0x01, 0x0E, 0x00, 0x00, 0x00, 0x07, 50, 50, 50), out _) == ResponseParseResult.InvalidLength),
                Check("parse-settings-out-of-range", () => HidResponses.ParseDisplaySettings(Report(0x01, 0x0E, 0x00, 0x00, 0x00, 0x06, 101, 50, 50), out _) == ResponseParseResult.OutOfRange),
                Check("parse-settings-other-response", () => HidResponses.ParseDisplaySettings(Report(0x01, 0x0F, 0x0F, 0x00, 0x00, 0x02), out _) == ResponseParseResult.NotThisResponse),
                Check("suspicious-reading", () => HidResponses.IsSuspicious(new DisplaySettings(1, 2, 0, 0, 0, 0))),
                Check("normal-reading", () => !HidResponses.IsSuspicious(new DisplaySettings(2, 2, 2, 0, 0, 1))),
                Check("parse-firmware", ParseFirmwareExample),
                Check("parse-firmware-binary", () => HidResponses.ParseFirmwareVersion(Report(0x01, 0x09, 0x00, 0x00, 0x00, 0x02, 0x41, 0x01), out _) == ResponseParseResult.OutOfRange),

                // DDC/CI: only VCP 0xD6 = 0x01/0x04 may be written; 0xD6, 0x10, 0x12 may be read.
                Check("ddc-allow-power-on", () => DdcRequests.CheckWrite(0xD6, 0x01) == DdcCheckResult.Allowed),
                Check("ddc-allow-power-soft-off", () => DdcRequests.CheckWrite(0xD6, 0x04) == DdcCheckResult.Allowed),
                Check("ddc-reject-power-hard-off", () => DdcRequests.CheckWrite(0xD6, 0x05) == DdcCheckResult.ValueNotAllowed),
                Check("ddc-reject-power-0", () => DdcRequests.CheckWrite(0xD6, 0x00) == DdcCheckResult.ValueNotAllowed),
                Check("ddc-reject-power-large", () => DdcRequests.CheckWrite(0xD6, 0x101) == DdcCheckResult.ValueNotAllowed),
                Check("ddc-deny-vcp-04", () => DdcRequests.CheckWrite(0x04, 0x01) == DdcCheckResult.DeniedPermanently),
                Check("ddc-deny-vcp-05", () => DdcRequests.CheckWrite(0x05, 0x01) == DdcCheckResult.DeniedPermanently),
                Check("ddc-deny-vcp-06", () => DdcRequests.CheckWrite(0x06, 0x01) == DdcCheckResult.DeniedPermanently),
                Check("ddc-deny-vcp-08", () => DdcRequests.CheckWrite(0x08, 0x01) == DdcCheckResult.DeniedPermanently),
                Check("ddc-deny-vcp-60", () => DdcRequests.CheckWrite(0x60, 0x0F) == DdcCheckResult.DeniedPermanently),
                Check("ddc-reject-write-luminance", () => DdcRequests.CheckWrite(0x10, 50) == DdcCheckResult.NotAllowed),
                Check("ddc-reject-write-contrast", () => DdcRequests.CheckWrite(0x12, 50) == DdcCheckResult.NotAllowed),
                Check("ddc-allow-read-power", () => DdcRequests.CheckRead(0xD6) == DdcCheckResult.Allowed),
                Check("ddc-allow-read-luminance", () => DdcRequests.CheckRead(0x10) == DdcCheckResult.Allowed),
                Check("ddc-allow-read-contrast", () => DdcRequests.CheckRead(0x12) == DdcCheckResult.Allowed),
                Check("ddc-reject-read-input", () => DdcRequests.CheckRead(0x60) == DdcCheckResult.NotAllowed),
                Check("ddc-power-state-mapping", PowerStateMapping),

                // Monitor pairing.
                Check("pair-edid-single", () => MonitorPairing.FindCandidates(new[] { Monitor("DELL", 0x1234, 2560, 1440), Monitor("CRX", 0xED00, 2560, 720) }).UniqueIndex == 1),
                Check("pair-edid-two-units", () => MonitorPairing.FindCandidates(new[] { Monitor("CRX", 0xED00, 2560, 720), Monitor("CRX", 0xED00, 720, 2560) }).Indices.Count == 2),
                Check("pair-not-other-model", () => MonitorPairing.FindCandidates(new[] { Monitor("ABC", 0x0001, 2560, 720) }).Indices.Count == 0),
                Check("pair-levels-unique", () => MonitorPairing.MatchByLevels(15, 50, new[] { new MonitorLevels(20, 50), null, new MonitorLevels(15, 50) }) == 2),
                Check("pair-levels-ambiguous", () => MonitorPairing.MatchByLevels(15, 50, new[] { new MonitorLevels(15, 50), new MonitorLevels(15, 50) }) == -1),

                // Swipe gestures: simulated touch reports, no touch screen involved.
                Check("gesture-4-down", () => IsSwipe(SimulateSwipe(4, 0, 0.4), 4, SwipeDirection.Down)),
                Check("gesture-3-right", () => IsSwipe(SimulateSwipe(3, 0.3, 0.05), 3, SwipeDirection.Right)),
                Check("gesture-5-up", () => IsSwipe(SimulateSwipe(5, 0, -0.3), 5, SwipeDirection.Up)),
                Check("gesture-4-left", () => IsSwipe(SimulateSwipe(4, -0.3, 0.1), 4, SwipeDirection.Left)),
                Check("gesture-too-short", () => SimulateSwipe(4, 0, 0.1)?.Outcome == GestureOutcome.TooShort),
                Check("gesture-one-finger", () => SimulateSwipe(1, 0, 0.5)?.Outcome == GestureOutcome.TooFewFingers),
                Check("gesture-fingers-one-by-one", FingersLandOneByOne),
                Check("gesture-stale-cancels", StaleContactsCancel),
                Check("gesture-match-setting", () => SimulateSwipe(5, 0, 0.4) is GestureResult r && r.Matches(GestureSettings.Default) && !r.Matches(GestureSettings.Default.WithFingers(4)) && !r.Matches(GestureSettings.Default.WithEnabled(false))),
                Check("gesture-default-5-down", () => GestureSettings.Default.Enabled && GestureSettings.Default.Fingers == 5 && GestureSettings.Default.Direction == SwipeDirection.Down),

                // Screen rotation: panel direction → direction on the picture.
                Check("rotate-none", () => GestureOrientation.ToScreen(SwipeDirection.Down, DisplayRotation.NotRotated) == SwipeDirection.Down),
                Check("rotate-unknown", () => GestureOrientation.ToScreen(SwipeDirection.Left, DisplayRotation.Unknown) == SwipeDirection.Left),
                Check("rotate-90", () => GestureOrientation.ToScreen(SwipeDirection.Right, DisplayRotation.Rotate90) == SwipeDirection.Down && GestureOrientation.ToScreen(SwipeDirection.Down, DisplayRotation.Rotate90) == SwipeDirection.Left),
                Check("rotate-180", () => GestureOrientation.ToScreen(SwipeDirection.Down, DisplayRotation.Rotate180) == SwipeDirection.Up && GestureOrientation.ToScreen(SwipeDirection.Left, DisplayRotation.Rotate180) == SwipeDirection.Right),
                Check("rotate-270", () => GestureOrientation.ToScreen(SwipeDirection.Left, DisplayRotation.Rotate270) == SwipeDirection.Down && GestureOrientation.ToScreen(SwipeDirection.Down, DisplayRotation.Rotate270) == SwipeDirection.Right),

                // Real distances: horizontal movement counts in panel heights.
                Check("gesture-long-side-distance", () => IsSwipe(SimulateSwipe(5, 0.06, 0), 5, SwipeDirection.Right) && SimulateSwipe(5, 0.03, 0)?.Outcome == GestureOutcome.TooShort),
                Check("gesture-diagonal-real-distance", () => IsSwipe(SimulateSwipe(5, 0.08, 0.15), 5, SwipeDirection.Right)),

                // Windows 11 gesture conflict.
                Check("conflict-win11-3-on", () => GestureConflictRule.ShouldWarn(GestureSettings.Default.WithFingers(3), true, WindowsTouchGestures.On)),
                Check("conflict-win11-4-up-unknown", () => GestureConflictRule.ShouldWarn(GestureSettings.Default.WithFingers(4).WithDirection(SwipeDirection.Up), true, WindowsTouchGestures.Unknown)),
                Check("conflict-win11-4-off", () => !GestureConflictRule.ShouldWarn(GestureSettings.Default.WithFingers(4), true, WindowsTouchGestures.Off)),
                Check("conflict-win11-5-on", () => !GestureConflictRule.ShouldWarn(GestureSettings.Default, true, WindowsTouchGestures.On)),
                Check("conflict-win10", () => !GestureConflictRule.ShouldWarn(GestureSettings.Default.WithFingers(3), false, WindowsTouchGestures.Unknown)),
                Check("conflict-gesture-off", () => !GestureConflictRule.ShouldWarn(GestureSettings.Default.WithFingers(3).WithEnabled(false), true, WindowsTouchGestures.On)),

                // Touch mapping: records are value name "20-<touch path>", data <monitor path>.
                Check("mapping-parse-name", () => TouchMappingCheck.TouchPathOf("20-" + ExampleTouchPath) == ExampleTouchPath && TouchMappingCheck.TouchPathOf("20") is null),
                Check("mapping-correct", () => TouchMappingCheck.Decide(MappingRecords(ExampleEdgeMonitorPath), ExampleTouchPath, ExampleEdgeMonitorPath) == TouchMappingState.Correct),
                Check("mapping-other-monitor", () => TouchMappingCheck.Decide(MappingRecords(ExampleOtherMonitorPath), ExampleTouchPath, ExampleEdgeMonitorPath) == TouchMappingState.OtherMonitor),
                Check("mapping-no-record", () => TouchMappingCheck.Decide(new List<KeyValuePair<string, string>>(), ExampleTouchPath, ExampleEdgeMonitorPath) == TouchMappingState.NoRecord),
                Check("mapping-monitor-unknown", () => TouchMappingCheck.Decide(MappingRecords(ExampleOtherMonitorPath), ExampleTouchPath, null) == TouchMappingState.Unknown),
                Check("mapping-ignore-case", () => TouchMappingCheck.Decide(MappingRecords(ExampleEdgeMonitorPath.ToUpperInvariant()), ExampleTouchPath.ToUpperInvariant(), ExampleEdgeMonitorPath) == TouchMappingState.Correct),

                // Start with Windows: the Run value and the Windows Startup apps setting.
                Check("startup-command-quoted", () => StartupCommand.Build(ExampleExecutablePath) == "\"" + ExampleExecutablePath + "\""),
                Check("startup-match-same", () => StartupCommand.Matches(StartupCommand.Build(ExampleExecutablePath), ExampleExecutablePath.ToUpperInvariant()) && StartupCommand.Matches(ExampleExecutablePath, ExampleExecutablePath)),
                Check("startup-other-location", () => StartupCommand.Evaluate("\"" + ExampleOtherExecutablePath + "\"", ExampleExecutablePath, null) == StartupState.OtherLocation),
                Check("startup-off-without-value", () => StartupCommand.Evaluate(null, ExampleExecutablePath, new byte[] { 0x03 }) == StartupState.Off),
                Check("startup-approved", () => StartupCommand.Evaluate(StartupCommand.Build(ExampleExecutablePath), ExampleExecutablePath, null) == StartupState.On && !StartupCommand.IsDisabledByWindows(new byte[] { 0x02, 0x00 }) && !StartupCommand.IsDisabledByWindows(new byte[] { 0x06 })),
                Check("startup-disabled-by-windows", () => StartupCommand.Evaluate(StartupCommand.Build(ExampleExecutablePath), ExampleExecutablePath, new byte[] { 0x03, 0x00 }) == StartupState.DisabledByWindows && StartupCommand.IsDisabledByWindows(new byte[] { 0x07 })),

                // Reading again after a wake-up.
                Check("resume-ignore-startup-display-on", () => Decisions(SystemPowerEvent.DisplayOn) == "N"),
                Check("resume-modern-standby", () => Decisions(SystemPowerEvent.DisplayOff, SystemPowerEvent.DisplayOn) == "NS"),
                Check("resume-hibernation", () => Decisions(SystemPowerEvent.DisplayOff, SystemPowerEvent.Suspending, SystemPowerEvent.ResumedByUser, SystemPowerEvent.ResumedAutomatic, SystemPowerEvent.DisplayOn) == "NNSSS"),
                Check("resume-sleep-again-cancels", () => Decisions(SystemPowerEvent.DisplayOff, SystemPowerEvent.DisplayOn, SystemPowerEvent.DisplayOff) == "NSC"),
                Check("resume-dimmed-ignored", () => Decisions(SystemPowerEvent.DisplayDimmed, SystemPowerEvent.DisplayOn) == "NN"),
                Check("resume-hibernation-reconnects", () => ConnectsAgain(SystemPowerEvent.DisplayOff, SystemPowerEvent.Suspending, SystemPowerEvent.ResumedByUser, SystemPowerEvent.ResumedAutomatic, SystemPowerEvent.DisplayOn)),
                Check("resume-display-only-reads", () => !ConnectsAgain(SystemPowerEvent.DisplayOff, SystemPowerEvent.DisplayOn)),

                // Color temperature: conversion to gains and back.
                Check("temperature-reference", () => ColorTemperature.Apply(Gains(1, 2, 3), 6500).Equals(Gains(151, 127, 139))),
                Check("temperature-factory", () => EstimatesNear(Gains(151, 127, 139), 6500, 0) && EstimatesNear(Gains(150, 127, 140), 6500, 200)),
                Check("temperature-marks", TemperatureMarksRoundTrip),
                Check("temperature-warm-to-cool", TemperatureOrder),
                Check("temperature-limits", () => ColorTemperature.Apply(Gains(1, 2, 3), 0).Equals(ColorTemperature.Apply(Gains(1, 2, 3), 2700)) && ColorTemperature.Apply(Gains(1, 2, 3), 99999).Equals(ColorTemperature.Apply(Gains(1, 2, 3), 10000))),
                Check("temperature-keeps-levels", () => ColorTemperature.Apply(new DisplaySettings(10, 20, 30, 1, 2, 3), 6500).Equals(new DisplaySettings(10, 20, 30, 151, 127, 139))),
                Check("temperature-custom", () => !ColorTemperature.TryEstimate(Gains(151, 30, 139), out _) && !ColorTemperature.TryEstimate(Gains(0, 255, 0), out _)),

                // Windows on a screen that is turned off.
                Check("off-screen-stay-visible", () => OffScreenRule.MoveTo("D1", "D2", "D1", new[] { "D1", "D2" }) is null && OffScreenRule.MoveTo("D1", null, "D1", new[] { "D1", "D2" }) is null),
                Check("off-screen-move-to-primary", () => OffScreenRule.MoveTo("D2", "d2", "D1", new[] { "D1", "D2", "D3" }) == "D1"),
                Check("off-screen-primary-is-off", () => OffScreenRule.MoveTo("D2", "D2", "D2", new[] { "D2", "D3" }) == "D3"),
                Check("off-screen-only-screen", () => OffScreenRule.MoveTo("D2", "D2", "D2", new[] { "D2" }) is null),
            };

            int passed = 0;
            var failed = new List<string>();
            foreach (KeyValuePair<string, Func<bool>> check in checks)
            {
                bool ok;
                try
                {
                    ok = check.Value();
                }
                catch (ArgumentException)
                {
                    ok = false;
                }

                if (ok)
                {
                    passed++;
                }
                else
                {
                    failed.Add(check.Key);
                }
            }

            return new SelfCheckResult(passed, failed.AsReadOnly());
        }

        /// <summary>
        /// Feeds power events to a new <see cref="ResumeTrigger"/> and returns its decisions as letters (N = none, S
        /// = schedule, C = cancel).
        /// </summary>
        private static string Decisions(params SystemPowerEvent[] events)
        {
            var trigger = new ResumeTrigger();
            var letters = new StringBuilder();
            foreach (SystemPowerEvent powerEvent in events)
            {
                ResumeDecision decision = trigger.OnEvent(powerEvent);
                letters.Append(decision == ResumeDecision.Schedule ? 'S' : decision == ResumeDecision.Cancel ? 'C' : 'N');
            }

            return letters.ToString();
        }

        /// <summary>
        /// Feeds power events to a new <see cref="ResumeTrigger"/> and returns whether the handling connects the
        /// device again.
        /// </summary>
        private static bool ConnectsAgain(params SystemPowerEvent[] events)
        {
            var trigger = new ResumeTrigger();
            foreach (SystemPowerEvent powerEvent in events)
            {
                _ = trigger.OnEvent(powerEvent);
            }

            return trigger.Executed();
        }

        private static DisplaySettings Gains(byte red, byte green, byte blue)
        {
            return new DisplaySettings(50, 50, 50, red, green, blue);
        }

        private static bool EstimatesNear(DisplaySettings settings, int expected, int tolerance)
        {
            return ColorTemperature.TryEstimate(settings, out int kelvin) && Math.Abs(kelvin - expected) <= tolerance;
        }

        private static bool TemperatureMarksRoundTrip()
        {
            foreach (int mark in ColorTemperature.Marks)
            {
                if (!EstimatesNear(ColorTemperature.Apply(Gains(1, 2, 3), mark), mark, 0)
                    || ColorTemperature.FromPosition(ColorTemperature.ToPosition(mark)) != mark)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks that a higher temperature never has more red or less blue, and that no gain exceeds the factory gain.
        /// </summary>
        private static bool TemperatureOrder()
        {
            DisplaySettings previous = ColorTemperature.Apply(Gains(1, 2, 3), ColorTemperature.Minimum);
            for (int kelvin = ColorTemperature.Minimum; kelvin <= ColorTemperature.Maximum; kelvin += ColorTemperature.Step)
            {
                DisplaySettings next = ColorTemperature.Apply(Gains(1, 2, 3), kelvin);
                if (next.Red > previous.Red || next.Blue < previous.Blue || next.Red > 151 || next.Green > 127 || next.Blue > 139)
                {
                    return false;
                }

                previous = next;
            }

            return true;
        }

        private static KeyValuePair<string, Func<bool>> Check(string name, Func<bool> test)
        {
            return new KeyValuePair<string, Func<bool>>(name, test);
        }

        private static bool ParseSettingsExample()
        {
            // Brightness 50, backlight 60, contrast 70, RGB 104/105/107.
            byte[] report = Report(0x01, 0x0E, 0x00, 0x00, 0x00, 0x06, 50, 60, 70, 104, 105, 107);
            return HidResponses.ParseDisplaySettings(report, out DisplaySettings? s) == ResponseParseResult.Ok
                && s is not null
                && s.Equals(new DisplaySettings(brightness: 50, contrast: 70, backlight: 60, red: 104, green: 105, blue: 107));
        }

        private static bool ParseFirmwareExample()
        {
            // "20250714V1".
            byte[] report = Report(0x01, 0x09, 0x00, 0x00, 0x00, 0x0A, 0x32, 0x30, 0x32, 0x35, 0x30, 0x37, 0x31, 0x34, 0x56, 0x31);
            return HidResponses.ParseFirmwareVersion(report, out string? version) == ResponseParseResult.Ok
                && version == "20250714V1";
        }

        private static bool PowerStateMapping()
        {
            return DdcRequests.ToPowerState(0x01) == PowerState.On
                && DdcRequests.ToPowerState(0x04) == PowerState.Off
                && DdcRequests.ToPowerState(0x05) == PowerState.Off
                && DdcRequests.ToPowerState(0x00) == PowerState.Unknown
                && DdcRequests.ToPowerState(0x06) == PowerState.Unknown;
        }

        /// <summary>
        /// Simulates <paramref name="fingers"/> fingers that touch, move by (<paramref name="dx"/>,
        /// <paramref name="dy"/>) in five reports 50 ms apart, and lift.
        /// </summary>
        private static GestureResult? SimulateSwipe(int fingers, double dx, double dy)
        {
            const int Steps = 5;
            const long StepMs = 50;
            var recognizer = new GestureRecognizer();
            for (int step = 0; step <= Steps; step++)
            {
                var contacts = new List<TouchContact>();
                for (int f = 0; f < fingers; f++)
                {
                    contacts.Add(new TouchContact(f, true, 0.3 + (f * 0.05) + (dx * step / Steps), 0.3 + (dy * step / Steps)));
                }

                if (recognizer.Update(step * StepMs, contacts) is not null)
                {
                    return null;
                }
            }

            return recognizer.Update((Steps + 1) * StepMs, Lifted(fingers));
        }

        private static bool IsSwipe(GestureResult? result, int fingers, SwipeDirection direction)
        {
            return result is not null && result.Outcome == GestureOutcome.Swipe && result.Fingers == fingers && result.Direction == direction;
        }

        /// <summary>
        /// Fingers land one at a time while the first one slides; only the movement after the fourth finger counts.
        /// </summary>
        private static bool FingersLandOneByOne()
        {
            var recognizer = new GestureRecognizer();
            long time = 0;
            for (int count = 1; count <= 4; count++)
            {
                var landing = new List<TouchContact>();
                for (int f = 0; f < count; f++)
                {
                    landing.Add(new TouchContact(f, true, 0.3 + (f * 0.05), f == 0 ? 0.2 + (0.1 * (count - 1) / 3.0) : 0.2));
                }

                time += 20;
                recognizer.Update(time, landing);
            }

            var moved = new List<TouchContact>();
            for (int f = 0; f < 4; f++)
            {
                moved.Add(new TouchContact(f, true, 0.3 + (f * 0.05), f == 0 ? 0.6 : 0.5));
            }

            time += 20;
            recognizer.Update(time, moved);
            time += 20;
            GestureResult? result = recognizer.Update(time, Lifted(4));
            return IsSwipe(result, 4, SwipeDirection.Down) && Math.Abs(result!.DeltaY - 0.3) < 1e-6;
        }

        /// <summary>
        /// Contacts whose lift is never reported are dropped after 1.5 s without a result; the next touch starts afresh.
        /// </summary>
        private static bool StaleContactsCancel()
        {
            var recognizer = new GestureRecognizer();
            var down = new List<TouchContact>();
            for (int f = 0; f < 4; f++)
            {
                down.Add(new TouchContact(f, true, 0.3 + (f * 0.05), 0.3));
            }

            recognizer.Update(0, down);
            bool cancelled = recognizer.Update(GestureRecognizer.ContactStaleMs + 500, new List<TouchContact>()) is null
                && recognizer.ActiveContacts == 0;
            recognizer.Update(GestureRecognizer.ContactStaleMs + 510, new List<TouchContact> { new TouchContact(9, true, 0.5, 0.5) });
            GestureResult? tap = recognizer.Update(GestureRecognizer.ContactStaleMs + 520, Lifted(1, 9));
            return cancelled && tap is not null && tap.Outcome == GestureOutcome.TooFewFingers && tap.Fingers == 1;
        }

        private static List<TouchContact> Lifted(int fingers, int firstId = 0)
        {
            var contacts = new List<TouchContact>();
            for (int f = 0; f < fingers; f++)
            {
                contacts.Add(new TouchContact(firstId + f, false, 0, 0));
            }

            return contacts;
        }

        private static MonitorInfo Monitor(string manufacturer, ushort productCode, int width, int height)
        {
            return new MonitorInfo(@"\\.\DISPLAY9", string.Empty, true, manufacturer, productCode, width, height, false, null, DisplayRotation.NotRotated);
        }

        /// <summary>
        /// One mapping record for <see cref="ExampleTouchPath"/>, plus one for another touch screen.
        /// </summary>
        private static List<KeyValuePair<string, string>> MappingRecords(string monitorPath)
        {
            return new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("20-" + ExampleOtherTouchPath, ExampleEdgeMonitorPath),
                new KeyValuePair<string, string>("20-" + ExampleTouchPath, monitorPath),
            };
        }

        private static bool AllEncodedWritesAllowed()
        {
            foreach (DisplaySetting setting in DisplaySettings.AllSettings)
            {
                byte[] low = HidRequests.EncodeWrite(setting, 0);
                byte[] high = HidRequests.EncodeWrite(setting, DisplaySettings.MaxValue(setting));
                if (HidRequests.Check(low) != RequestCheckResult.Allowed || HidRequests.Check(high) != RequestCheckResult.Allowed)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentOutOfRangeException)
            {
                return true;
            }
        }

        private static bool SameReport(byte[] actual, params byte[] expectedPrefix)
        {
            byte[] expected = Report(expectedPrefix);
            if (actual.Length != expected.Length)
            {
                return false;
            }

            for (int i = 0; i < actual.Length; i++)
            {
                if (actual[i] != expected[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static byte[] Report(params byte[] prefix)
        {
            var report = new byte[EdgeProtocol.ReportLength];
            Array.Copy(prefix, report, prefix.Length);
            return report;
        }
    }
}
