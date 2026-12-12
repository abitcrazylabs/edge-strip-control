using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Gestures;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Resources;

namespace EdgeStripControl.UI
{
    /// <summary>Builds the localized text shown in the diagnostics view.</summary>
    internal static class DiagnosticsText
    {
        /// <summary>Builds the device summary.</summary>
        /// <param name="devices">The device manager.</param>
        /// <param name="power">The screen power service.</param>
        /// <param name="gestures">The gesture service (touch input counters, read only).</param>
        /// <param name="settings">The current settings (gesture setting).</param>
        /// <param name="startup">The "Start with Windows" state.</param>
        /// <param name="systemPower">The recorded Windows power events.</param>
        /// <param name="selfCheck">The last self-check result, or <see langword="null"/> if not run.</param>
        /// <returns>The summary text, one item per line.</returns>
        public static string BuildSummary(DeviceManager devices, PowerService power, GestureService gestures, AppSettings settings, StartupState startup, SystemPowerMonitor systemPower, SelfCheckResult? selfCheck)
        {
            var text = new StringBuilder();
            string state = StateName(devices.State);
            if (devices.State == DeviceState.Error)
            {
                state = Format(Strings.DiagStateWithError, state, ErrorName(devices.Error));
            }

            AppendLine(text, Format(Strings.DiagState, state));

            EdgeController? controller = devices.Current;
            if (controller is not null)
            {
                // Only the first 8 characters of the hash are shown; never the serial number.
                AppendLine(text, Format(Strings.DiagDevice, controller.Number, DeviceIdentity.ShortId(controller.DeviceId), YesNo(controller.Channel.HasSerialNumber)));
            }

            AppendLine(text, Format(Strings.DiagLastRead, controller?.LastReadTime is DateTime lastRead
                ? lastRead.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                : Strings.DiagNotAvailable));
            AppendLine(text, Format(Strings.DiagFirmware, controller?.FirmwareVersion ?? Strings.DiagNotAvailable));

            DisplaySettings? s = controller?.Settings;
            if (s is null)
            {
                AppendLine(text, Format(Strings.DiagSettingsNone, Strings.DiagNotAvailable));
            }
            else
            {
                AppendLine(text, Format(Strings.DiagSettings, s.Brightness, s.Contrast, s.Backlight, s.Red, s.Green, s.Blue));
                if (!controller!.SettingsConfirmed)
                {
                    AppendLine(text, Strings.DiagSettingsUnconfirmed);
                }
            }

            DevicePower? unit = power.Current;
            AppendLine(text, Format(
                Strings.DiagPower,
                PowerName(unit?.State ?? PowerState.Unknown),
                unit?.LastValue is uint value ? "0x" + value.ToString("X2", CultureInfo.InvariantCulture) : Strings.DiagNotAvailable,
                unit?.MonitorName ?? Strings.DiagNotAvailable,
                PairingName(unit?.MonitorMethod ?? PairingMethod.None)));
            if (unit is not null && unit.LastFailure != PowerFailure.None)
            {
                AppendLine(text, Format(Strings.DiagPowerFailure, unit.LastFailure));
            }

            if (devices.UncontrolledCount > 0)
            {
                AppendLine(text, Format(Strings.DiagUncontrolled, devices.UncontrolledCount));
            }

            AppendGestures(text, gestures, power, settings.Gestures);
            AppendLine(text, Format(Strings.DiagStartup, startup));
            AppendSystemPower(text, systemPower);

            text.AppendLine();
            AppendDiscovery(text, devices.Discovery);

            if (selfCheck is not null)
            {
                text.AppendLine();
                AppendLine(text, Format(Strings.DiagSelfCheckResult, selfCheck.Passed, selfCheck.FailedChecks.Count, string.Join(", ", selfCheck.FailedChecks)));
            }

            return text.ToString();
        }

        /// <summary>
        /// Formats one diagnostic event as a log line.
        /// </summary>
        /// <param name="entry">The event.</param>
        /// <returns>The log line.</returns>
        public static string FormatEntry(DiagnosticEntry entry)
        {
            string time = entry.Time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
            string kind = KindName(entry.Kind);
            return string.IsNullOrEmpty(entry.Detail) ? time + "  " + kind : time + "  " + kind + "  " + entry.Detail;
        }

        private static void AppendGestures(StringBuilder text, GestureService gestures, PowerService power, GestureSettings setting)
        {
            AppendLine(text, Format(Strings.DiagGestureSetting, setting.Enabled ? Strings.DiagYes : Strings.DiagNo, setting.Fingers, setting.Direction));
            AppendLine(text, Format(Strings.DiagWindowsGestures, gestures.ReadWindowsGestures()));

            ITouchSource touch = gestures.Touch;
            string state = gestures.ListenState == TouchListenState.RegistrationFailed
                ? gestures.ListenState + " (error " + touch.LastError.ToString(CultureInfo.InvariantCulture) + ")"
                : gestures.ListenState.ToString();
            AppendLine(text, Format(
                Strings.DiagTouchInput,
                state,
                touch.DeviceReports,
                touch.IgnoredReports,
                touch.UnreadableReports,
                touch.LastDeviceReport is DateTime last ? last.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) : Strings.DiagNotAvailable));
            if (touch.ContactSlots > 0)
            {
                AppendLine(text, Format(Strings.DiagTouchLayout, touch.ContactSlots, YesNo(touch.HasContactCount)));
            }

            AppendLine(text, Format(Strings.DiagLastGesture, gestures.LastGesture is GestureResult result ? GestureService.Describe(result, setting) : Strings.DiagNotAvailable));
            AppendLine(text, Format(
                Strings.DiagGestureAction,
                gestures.LastAction ?? Strings.DiagNotAvailable,
                gestures.LastRotation is DisplayRotation rotation ? rotation.ToString() : Strings.DiagNotAvailable));
            AppendLine(text, Format(Strings.DiagTouchMapping, gestures.TouchMapping, DevicePaths.Mask(power.Current?.MonitorDevicePath)));
        }

        private static void AppendSystemPower(StringBuilder text, SystemPowerMonitor systemPower)
        {
            // Kept in memory even while the Diagnostics tab is closed, so sleep and wake can be checked afterwards.
            IReadOnlyList<SystemPowerRecord> records = systemPower.Snapshot();
            AppendLine(text, Format(Strings.DiagSystemPower, YesNo(systemPower.DisplayNotificationsRegistered), records.Count));
            foreach (SystemPowerRecord record in records)
            {
                AppendLine(text, "  " + record.Time.ToString("MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + record.PowerEvent);
            }

            AppendLine(text, Format(Strings.DiagWakeUp, systemPower.LastHandling ?? Strings.DiagNotAvailable));
        }

        private static void AppendDiscovery(StringBuilder text, DiscoveryResult? discovery)
        {
            if (discovery is null)
            {
                AppendLine(text, Format(Strings.DiagControl, 0, 0));
                return;
            }

            AppendLine(text, Format(Strings.DiagControl, discovery.ControlChannels.Count, discovery.RejectedCandidates));
            foreach (ControlChannelInfo channel in discovery.ControlChannels)
            {
                AppendLine(text, Format(Strings.DiagControlDetail, channel.ProductId, channel.UsagePage, channel.Usage, channel.InputReportLength, channel.OutputReportLength));
                AppendLine(text, Format(Strings.DiagControlPath, DevicePaths.Mask(channel.DevicePath)));

                TouchPairing touch = channel.Touch;
                AppendLine(text, Format(Strings.DiagTouch, touch.TouchScreensFound, PairingName(touch.Method), YesNo(touch.AnySameContainer), YesNo(touch.AnySameHub)));
                if (touch.Method != PairingMethod.None)
                {
                    AppendLine(text, Format(Strings.DiagTouchDevice, touch.VendorId, touch.ProductId));
                    AppendLine(text, Format(Strings.DiagTouchPath, DevicePaths.Mask(touch.DevicePath)));
                }
            }

            if (discovery.ControlChannels.Count == 0)
            {
                AppendLine(text, Format(Strings.DiagTouch, discovery.TouchScreensFound, PairingName(PairingMethod.None), Strings.DiagNo, Strings.DiagNo));
            }

            AppendLine(text, Format(Strings.DiagMonitors, discovery.Monitors.Count, PairingName(discovery.MonitorMethod)));
            for (int i = 0; i < discovery.Monitors.Count; i++)
            {
                MonitorInfo m = discovery.Monitors[i];
                AppendLine(text, Format(
                    Strings.DiagMonitorLine,
                    i == discovery.MonitorIndex ? "*" : " ",
                    m.GdiName,
                    m.FriendlyName,
                    m.EdidIdsValid ? m.EdidManufacturer : Strings.DiagNotAvailable,
                    m.EdidProductCode,
                    m.Width,
                    m.Height,
                    YesNo(m.SameContainer)));
            }
        }

        private static string StateName(DeviceState state)
        {
            return state switch
            {
                DeviceState.Connecting => Strings.StateConnecting,
                DeviceState.Ready => Strings.StateReady,
                DeviceState.Error => Strings.StateError,
                DeviceState.Disconnected => Strings.StateDisconnected,
                _ => Strings.StateNotFound,
            };
        }

        private static string ErrorName(DeviceError error)
        {
            return error switch
            {
                DeviceError.MultipleDevices => Strings.ErrorMultipleDevices,
                DeviceError.OpenFailed => Strings.ErrorOpenFailed,
                DeviceError.NoResponse => Strings.ErrorNoResponse,
                DeviceError.InvalidResponse => Strings.ErrorInvalidResponse,
                DeviceError.RequestRejected => Strings.ErrorRequestRejected,
                _ => Strings.DiagNotAvailable,
            };
        }

        private static string PairingName(PairingMethod method)
        {
            return method switch
            {
                PairingMethod.ContainerId => Strings.PairingContainerId,
                PairingMethod.UsbHub => Strings.PairingUsbHub,
                PairingMethod.NativeResolution => Strings.PairingNativeResolution,
                PairingMethod.EdidModel => Strings.PairingEdidModel,
                PairingMethod.ValueMatch => Strings.PairingValueMatch,
                _ => Strings.PairingNone,
            };
        }

        private static string PowerName(PowerState state)
        {
            return state switch
            {
                PowerState.On => Strings.PowerStateOn,
                PowerState.Off => Strings.PowerStateOff,
                PowerState.Unavailable => Strings.PowerStateUnavailable,
                PowerState.NotPaired => Strings.PowerStateNotPaired,
                PowerState.NoDisplay => Strings.PowerStateNoDisplay,
                _ => Strings.PowerStateUnknown,
            };
        }

        private static string KindName(DiagnosticKind kind)
        {
            return kind switch
            {
                DiagnosticKind.PacketSent => Strings.KindPacketSent,
                DiagnosticKind.PacketReceived => Strings.KindPacketReceived,
                DiagnosticKind.PacketSkipped => Strings.KindPacketSkipped,
                DiagnosticKind.RequestRejected => Strings.KindRequestRejected,
                DiagnosticKind.ReadTimeout => Strings.KindReadTimeout,
                DiagnosticKind.SuspiciousReading => Strings.KindSuspiciousReading,
                DiagnosticKind.InvalidResponse => Strings.KindInvalidResponse,
                DiagnosticKind.DiscoveryCompleted => Strings.KindDiscoveryCompleted,
                DiagnosticKind.StateChanged => Strings.KindStateChanged,
                DiagnosticKind.DeviceArrived => Strings.KindDeviceArrived,
                DiagnosticKind.DeviceRemoved => Strings.KindDeviceRemoved,
                DiagnosticKind.IoError => Strings.KindIoError,
                DiagnosticKind.DdcRead => Strings.KindDdcRead,
                DiagnosticKind.DdcWrite => Strings.KindDdcWrite,
                DiagnosticKind.DdcFailed => Strings.KindDdcFailed,
                DiagnosticKind.PowerChanged => Strings.KindPowerChanged,
                DiagnosticKind.TouchInput => Strings.KindTouchInput,
                DiagnosticKind.Gesture => Strings.KindGesture,
                DiagnosticKind.SystemPower => Strings.KindSystemPower,
                _ => kind.ToString(),
            };
        }

        private static string YesNo(bool value)
        {
            return value ? Strings.DiagYes : Strings.DiagNo;
        }

        private static string Format(string format, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }

        private static void AppendLine(StringBuilder text, string line)
        {
            text.Append(line).Append(Environment.NewLine);
        }
    }
}
