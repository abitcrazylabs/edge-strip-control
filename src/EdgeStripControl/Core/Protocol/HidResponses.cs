using System.Text;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>
    /// Result of parsing a control channel response.
    /// </summary>
    internal enum ResponseParseResult
    {
        /// <summary>The response was parsed successfully.</summary>
        Ok = 0,

        /// <summary>The report is not a response to the expected command (it should be skipped).</summary>
        NotThisResponse = 1,

        /// <summary>The payload length is not one of the accepted values.</summary>
        InvalidLength = 2,

        /// <summary>A value is outside its legal range.</summary>
        OutOfRange = 3,

        /// <summary>The response contains no readable text.</summary>
        Empty = 4,
    }

    /// <summary>Parses control channel responses.</summary>
    internal static class HidResponses
    {
        private const int BrightnessOffset = EdgeProtocol.PayloadOffset;
        private const int BacklightOffset = EdgeProtocol.PayloadOffset + 1;
        private const int ContrastOffset = EdgeProtocol.PayloadOffset + 2;
        private const int RedOffset = EdgeProtocol.PayloadOffset + 3;
        private const int GreenOffset = EdgeProtocol.PayloadOffset + 4;
        private const int BlueOffset = EdgeProtocol.PayloadOffset + 5;

        /// <summary>Returns whether a report is a response to <paramref name="command"/>.</summary>
        /// <param name="report">The received report.</param>
        /// <param name="command">The command that was sent.</param>
        /// <returns><see langword="true"/> if the report ID and command echo match.</returns>
        public static bool IsResponseTo(byte[]? report, byte command)
        {
            return report is not null
                && report.Length == EdgeProtocol.ReportLength
                && report[0] == EdgeProtocol.ReportId
                && report[EdgeProtocol.CommandOffset] == command;
        }

        /// <summary>Parses a display settings response (command 0x0E).</summary>
        /// <param name="report">The received report.</param>
        /// <param name="settings">The parsed values when the result is <see cref="ResponseParseResult.Ok"/>.</param>
        /// <returns>The parse result.</returns>
        public static ResponseParseResult ParseDisplaySettings(byte[]? report, out DisplaySettings? settings)
        {
            settings = null;
            if (!IsResponseTo(report, EdgeProtocol.CommandReadDisplaySettings))
            {
                return ResponseParseResult.NotThisResponse;
            }

            byte[] r = report!;
            bool lengthAccepted = false;
            foreach (byte length in EdgeProtocol.AcceptedSettingsPayloadLengths)
            {
                lengthAccepted |= r[EdgeProtocol.PayloadLengthOffset] == length;
            }

            if (!lengthAccepted)
            {
                return ResponseParseResult.InvalidLength;
            }

            byte brightness = r[BrightnessOffset];
            byte backlight = r[BacklightOffset];
            byte contrast = r[ContrastOffset];
            if (!DisplaySettings.IsValidLevel(brightness) || !DisplaySettings.IsValidLevel(backlight) || !DisplaySettings.IsValidLevel(contrast))
            {
                return ResponseParseResult.OutOfRange;
            }

            settings = new DisplaySettings(brightness, contrast, backlight, r[RedOffset], r[GreenOffset], r[BlueOffset]);
            return ResponseParseResult.Ok;
        }

        /// <summary>
        /// Returns whether a reading looks like a device that is not ready yet: all levels at or below 2 and all RGB
        /// values 0. Such a reading must be confirmed by reading again.
        /// </summary>
        /// <param name="settings">The reading to check.</param>
        /// <returns><see langword="true"/> if the reading is suspicious.</returns>
        public static bool IsSuspicious(DisplaySettings settings)
        {
            return settings.Brightness <= EdgeProtocol.SuspiciousLevelThreshold
                && settings.Backlight <= EdgeProtocol.SuspiciousLevelThreshold
                && settings.Contrast <= EdgeProtocol.SuspiciousLevelThreshold
                && settings.Red == 0
                && settings.Green == 0
                && settings.Blue == 0;
        }

        /// <summary>
        /// Parses a firmware version response (command 0x09): printable ASCII text from byte 6, ending at the first
        /// zero byte.
        /// </summary>
        /// <param name="report">The received report.</param>
        /// <param name="version">The version text when the result is <see cref="ResponseParseResult.Ok"/>.</param>
        /// <returns>The parse result.</returns>
        public static ResponseParseResult ParseFirmwareVersion(byte[]? report, out string? version)
        {
            version = null;
            if (!IsResponseTo(report, EdgeProtocol.CommandReadFirmwareVersion))
            {
                return ResponseParseResult.NotThisResponse;
            }

            var text = new StringBuilder();
            for (int i = EdgeProtocol.PayloadOffset; i < report!.Length; i++)
            {
                byte b = report[i];
                if (b == 0)
                {
                    break;
                }

                if (b < 0x20 || b > 0x7E)
                {
                    return ResponseParseResult.OutOfRange;
                }

                text.Append((char)b);
            }

            if (text.Length == 0)
            {
                return ResponseParseResult.Empty;
            }

            version = text.ToString();
            return ResponseParseResult.Ok;
        }
    }
}
