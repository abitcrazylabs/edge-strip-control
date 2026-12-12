using System;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>
    /// Read requests that may be sent to the control channel.
    /// </summary>
    internal enum EdgeReadRequest
    {
        /// <summary>Read brightness, backlight, contrast, and RGB (command 0x0E).</summary>
        DisplaySettings = 0,

        /// <summary>Read the firmware version text (command 0x09).</summary>
        FirmwareVersion = 1,
    }

    /// <summary>
    /// Result of checking a request against the allow-list and deny-list.
    /// </summary>
    internal enum RequestCheckResult
    {
        /// <summary>The request may be sent.</summary>
        Allowed = 0,

        /// <summary>The request is not exactly one report long or does not start with the report ID.</summary>
        MalformedReport = 1,

        /// <summary>The request is on the permanent deny-list (factory reset).</summary>
        DeniedPermanently = 2,

        /// <summary>The command, or the write group/selector, is not on the allow-list.</summary>
        NotAllowed = 3,

        /// <summary>The request carries unexpected non-zero bytes.</summary>
        UnexpectedPayload = 4,

        /// <summary>A write request carries a value outside the legal range of its setting.</summary>
        ValueOutOfRange = 5,
    }

    /// <summary>Builds control channel requests and checks them against the allow-list and deny-list.</summary>
    internal static class HidRequests
    {
        /// <summary>Returns the command byte for a read request.</summary>
        /// <param name="request">The read request.</param>
        /// <returns>The command byte.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="request"/> is not defined.</exception>
        public static byte GetCommand(EdgeReadRequest request)
        {
            return request switch
            {
                EdgeReadRequest.DisplaySettings => EdgeProtocol.CommandReadDisplaySettings,
                EdgeReadRequest.FirmwareVersion => EdgeProtocol.CommandReadFirmwareVersion,
                _ => throw new ArgumentOutOfRangeException(nameof(request), request, "Unknown read request."),
            };
        }

        /// <summary>
        /// Encodes a read request as one full report: report ID, command, then zeros.
        /// </summary>
        /// <param name="request">The read request.</param>
        /// <returns>A new 64-byte report.</returns>
        public static byte[] EncodeRead(EdgeReadRequest request)
        {
            var report = new byte[EdgeProtocol.ReportLength];
            report[0] = EdgeProtocol.ReportId;
            report[EdgeProtocol.CommandOffset] = GetCommand(request);
            return report;
        }

        /// <summary>Returns the write group and selector of a display setting.</summary>
        /// <param name="setting">The setting.</param>
        /// <param name="group">The write group byte.</param>
        /// <param name="selector">The selector byte within the group.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="setting"/> is not defined.</exception>
        public static void GetWriteTarget(DisplaySetting setting, out byte group, out byte selector)
        {
            switch (setting)
            {
                case DisplaySetting.Brightness:
                    group = EdgeProtocol.WriteGroupPicture;
                    selector = EdgeProtocol.SelectorBrightness;
                    break;
                case DisplaySetting.Contrast:
                    group = EdgeProtocol.WriteGroupPicture;
                    selector = EdgeProtocol.SelectorContrast;
                    break;
                case DisplaySetting.Backlight:
                    group = EdgeProtocol.WriteGroupPicture;
                    selector = EdgeProtocol.SelectorBacklight;
                    break;
                case DisplaySetting.Red:
                    group = EdgeProtocol.WriteGroupColor;
                    selector = EdgeProtocol.SelectorRed;
                    break;
                case DisplaySetting.Green:
                    group = EdgeProtocol.WriteGroupColor;
                    selector = EdgeProtocol.SelectorGreen;
                    break;
                case DisplaySetting.Blue:
                    group = EdgeProtocol.WriteGroupColor;
                    selector = EdgeProtocol.SelectorBlue;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(setting), setting, "Unknown display setting.");
            }
        }

        /// <summary>
        /// Encodes a write request as one full report: <c>01 0F 00 00 00 00 group selector value</c>, then zeros.
        /// </summary>
        /// <param name="setting">The setting to write.</param>
        /// <param name="value">The value; must be within the legal range of <paramref name="setting"/>.</param>
        /// <returns>A new 64-byte report.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside the legal range.</exception>
        public static byte[] EncodeWrite(DisplaySetting setting, byte value)
        {
            if (value > DisplaySettings.MaxValue(setting))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The value is outside the legal range of the setting.");
            }

            GetWriteTarget(setting, out byte group, out byte selector);
            var report = new byte[EdgeProtocol.ReportLength];
            report[0] = EdgeProtocol.ReportId;
            report[EdgeProtocol.CommandOffset] = EdgeProtocol.CommandWriteSetting;
            report[EdgeProtocol.WriteGroupOffset] = group;
            report[EdgeProtocol.WriteSelectorOffset] = selector;
            report[EdgeProtocol.WriteValueOffset] = value;
            return report;
        }

        /// <summary>Checks a report against the deny-list first, then the allow-list.</summary>
        /// <param name="report">The full report to send.</param>
        /// <returns>The check result; only <see cref="RequestCheckResult.Allowed"/> may be sent.</returns>
        public static RequestCheckResult Check(byte[]? report)
        {
            if (report is null || report.Length != EdgeProtocol.ReportLength || report[0] != EdgeProtocol.ReportId)
            {
                return RequestCheckResult.MalformedReport;
            }

            byte command = report[EdgeProtocol.CommandOffset];

            // Deny-list takes precedence over everything else.
            if (command == EdgeProtocol.CommandWriteSetting
                && report[EdgeProtocol.WriteGroupOffset] == EdgeProtocol.DeniedFactoryResetGroup)
            {
                return RequestCheckResult.DeniedPermanently;
            }

            if (command == EdgeProtocol.CommandWriteSetting)
            {
                return CheckWrite(report);
            }

            if (command != EdgeProtocol.CommandReadDisplaySettings && command != EdgeProtocol.CommandReadFirmwareVersion)
            {
                return RequestCheckResult.NotAllowed;
            }

            return AllZero(report, EdgeProtocol.CommandOffset + 1, report.Length)
                ? RequestCheckResult.Allowed
                : RequestCheckResult.UnexpectedPayload;
        }

        private static RequestCheckResult CheckWrite(byte[] report)
        {
            byte group = report[EdgeProtocol.WriteGroupOffset];
            byte selector = report[EdgeProtocol.WriteSelectorOffset];
            ushort target = (ushort)((group << 8) | selector);
            bool allowedTarget = false;
            foreach (ushort allowed in EdgeProtocol.AllowedWriteTargets)
            {
                allowedTarget |= allowed == target;
            }

            if (!allowedTarget)
            {
                return RequestCheckResult.NotAllowed;
            }

            // Bytes 2-5 (reserved, packet number, payload length) are zero in every write, and nothing may follow the
            // value.
            if (!AllZero(report, EdgeProtocol.CommandOffset + 1, EdgeProtocol.WriteGroupOffset)
                || !AllZero(report, EdgeProtocol.WriteValueOffset + 1, report.Length))
            {
                return RequestCheckResult.UnexpectedPayload;
            }

            byte value = report[EdgeProtocol.WriteValueOffset];
            if (group == EdgeProtocol.WriteGroupPicture && value > EdgeProtocol.MaxLevel)
            {
                return RequestCheckResult.ValueOutOfRange;
            }

            return RequestCheckResult.Allowed;
        }

        private static bool AllZero(byte[] report, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (report[i] != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
