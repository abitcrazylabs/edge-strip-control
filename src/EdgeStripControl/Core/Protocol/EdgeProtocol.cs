using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>Hardware constants for the XENEON EDGE control channel and related devices.</summary>
    internal static class EdgeProtocol
    {
        /// <summary>USB vendor ID of Corsair.</summary>
        public const ushort VendorId = 0x1B1C;

        /// <summary>USB product IDs of supported control channels.</summary>
        public static IReadOnlyList<ushort> SupportedProductIds { get; } = Array.AsReadOnly(new ushort[] { 0x1D0D });

        /// <summary>Vendor-defined HID usage page of the control channel.</summary>
        public const ushort ControlUsagePage = 0xFF1B;

        /// <summary>Vendor-defined HID usage of the control channel.</summary>
        public const ushort ControlUsage = 0x91;

        /// <summary>Report ID used for every request and response.</summary>
        public const byte ReportId = 0x01;

        /// <summary>Input and output report length including the report ID byte.</summary>
        public const int ReportLength = 64;

        /// <summary>Byte offset of the command byte in a report.</summary>
        public const int CommandOffset = 1;

        /// <summary>Byte offset of the payload length byte in a report.</summary>
        public const int PayloadLengthOffset = 5;

        /// <summary>Byte offset of the first payload byte in a report.</summary>
        public const int PayloadOffset = 6;

        /// <summary>Command: read display settings (brightness, backlight, contrast, RGB).</summary>
        public const byte CommandReadDisplaySettings = 0x0E;

        /// <summary>Command: read the display firmware version as ASCII text.</summary>
        public const byte CommandReadFirmwareVersion = 0x09;

        /// <summary>Command: write a display setting.</summary>
        public const byte CommandWriteSetting = 0x0F;

        /// <summary>Write group that resets the display to factory state.</summary>
        public const byte DeniedFactoryResetGroup = 0xFF;

        /// <summary>Byte offset of the write group selector in a 0x0F request.</summary>
        public const int WriteGroupOffset = 6;

        /// <summary>Byte offset of the setting selector within the write group in a 0x0F request.</summary>
        public const int WriteSelectorOffset = 7;

        /// <summary>Byte offset of the value in a 0x0F request.</summary>
        public const int WriteValueOffset = 8;

        /// <summary>Write group for brightness, contrast, and backlight (values 0–100).</summary>
        public const byte WriteGroupPicture = 0x02;

        /// <summary>Write group for the red, green, and blue gains (values 0–255).</summary>
        public const byte WriteGroupColor = 0x03;

        /// <summary>Selector for backlight in <see cref="WriteGroupPicture"/>.</summary>
        public const byte SelectorBacklight = 0x00;

        /// <summary>Selector for contrast in <see cref="WriteGroupPicture"/>.</summary>
        public const byte SelectorContrast = 0x01;

        /// <summary>Selector for brightness in <see cref="WriteGroupPicture"/>.</summary>
        public const byte SelectorBrightness = 0x02;

        /// <summary>Selector for the red gain in <see cref="WriteGroupColor"/>.</summary>
        public const byte SelectorRed = 0x01;

        /// <summary>Selector for the green gain in <see cref="WriteGroupColor"/>.</summary>
        public const byte SelectorGreen = 0x02;

        /// <summary>Selector for the blue gain in <see cref="WriteGroupColor"/>.</summary>
        public const byte SelectorBlue = 0x03;

        /// <summary>
        /// The only group/selector pairs that may be written, encoded as (group &lt;&lt; 8) | selector.
        /// </summary>
        public static IReadOnlyList<ushort> AllowedWriteTargets { get; } = Array.AsReadOnly(new ushort[]
        {
            (WriteGroupPicture << 8) | SelectorBacklight,
            (WriteGroupPicture << 8) | SelectorContrast,
            (WriteGroupPicture << 8) | SelectorBrightness,
            (WriteGroupColor << 8) | SelectorRed,
            (WriteGroupColor << 8) | SelectorGreen,
            (WriteGroupColor << 8) | SelectorBlue,
        });

        /// <summary>Highest legal value for brightness, contrast, and backlight.</summary>
        public const byte MaxLevel = 100;

        /// <summary>Payload lengths accepted for a display settings response.</summary>
        public static IReadOnlyList<byte> AcceptedSettingsPayloadLengths { get; } = Array.AsReadOnly(new byte[] { 6, 29 });

        /// <summary>Minimum spacing between two commands.</summary>
        public static readonly TimeSpan MinCommandSpacing = TimeSpan.FromMilliseconds(80);

        /// <summary>Time to wait for the optional write confirmation.</summary>
        public static readonly TimeSpan WriteConfirmTimeout = TimeSpan.FromSeconds(1);

        /// <summary>Wait after the last write before reading the values back.</summary>
        public static readonly TimeSpan ReadBackDelay = TimeSpan.FromMilliseconds(200);

        /// <summary>Time to wait for a read response.</summary>
        public static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

        /// <summary>Maximum attempts for one read request.</summary>
        public const int MaxReadAttempts = 3;

        /// <summary>Delays before the second and third read attempts.</summary>
        public static IReadOnlyList<TimeSpan> ReadRetryDelays { get; } = Array.AsReadOnly(new[]
        {
            TimeSpan.FromMilliseconds(150),
            TimeSpan.FromMilliseconds(300),
        });

        /// <summary>Extra reads allowed when a display settings reading looks like a not-yet-ready device.</summary>
        public const int MaxSuspiciousRereads = 2;

        /// <summary>Levels at or below this value (with all RGB values 0) are treated as suspicious.</summary>
        public const byte SuspiciousLevelThreshold = 2;

        // ----- Monitor identification -----

        /// <summary>EDID manufacturer code of the XENEON EDGE monitor.</summary>
        public const string EdidManufacturer = "CRX";

        /// <summary>EDID product code of the XENEON EDGE monitor.</summary>
        public const ushort EdidProductCode = 0xED00;

        /// <summary>Long side of the panel's native resolution (fallback when no EDID IDs are available).</summary>
        public const int NativeLongSide = 2560;

        /// <summary>Short side of the panel's native resolution (fallback when no EDID IDs are available).</summary>
        public const int NativeShortSide = 720;

        // ----- DDC/CI -----

        /// <summary>VCP code: power mode (MCCS 0xD6).</summary>
        public const byte VcpPowerMode = 0xD6;

        /// <summary>VCP code: luminance (MCCS 0x10); read only, for monitor pairing.</summary>
        public const byte VcpLuminance = 0x10;

        /// <summary>VCP code: contrast (MCCS 0x12); read only, for monitor pairing.</summary>
        public const byte VcpContrast = 0x12;

        /// <summary>Power mode value: on (MCCS).</summary>
        public const byte PowerOn = 0x01;

        /// <summary>Power mode value: soft off (MCCS).</summary>
        public const byte PowerSoftOff = 0x04;

        /// <summary>Power mode value: hard off (MCCS).</summary>
        public const byte PowerHardOff = 0x05;

        /// <summary>The only VCP codes that may be read.</summary>
        public static IReadOnlyList<byte> AllowedVcpReads { get; } = Array.AsReadOnly(new byte[] { VcpPowerMode, VcpLuminance, VcpContrast });

        /// <summary>The only values that may be written to <see cref="VcpPowerMode"/>.</summary>
        public static IReadOnlyList<byte> AllowedPowerValues { get; } = Array.AsReadOnly(new byte[] { PowerOn, PowerSoftOff });

        /// <summary>
        /// VCP codes that are never written, checked before the allow-list: 0x04, 0x05, 0x06, 0x08 (factory and other
        /// resets) and 0x60 (input source; switching away may make the display unreachable).
        /// </summary>
        public static IReadOnlyList<byte> DeniedVcpCodes { get; } = Array.AsReadOnly(new byte[] { 0x04, 0x05, 0x06, 0x08, 0x60 });

        /// <summary>Maximum attempts for one DDC/CI call.</summary>
        public const int DdcMaxAttempts = 3;

        /// <summary>Delays before the second and third DDC/CI attempts.</summary>
        public static IReadOnlyList<TimeSpan> DdcRetryDelays { get; } = Array.AsReadOnly(new[]
        {
            TimeSpan.FromMilliseconds(300),
            TimeSpan.FromMilliseconds(600),
        });

        /// <summary>
        /// Wait after writing the power mode before the first read-back, so the display can switch.
        /// </summary>
        public static readonly TimeSpan PowerReadBackDelay = TimeSpan.FromMilliseconds(500);

        /// <summary>How long the read-back may take to confirm a power change.</summary>
        public static readonly TimeSpan PowerConfirmTimeout = TimeSpan.FromSeconds(5);

        /// <summary>Wait between two read-backs while a power change is being confirmed.</summary>
        public static readonly TimeSpan PowerConfirmInterval = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// After a power change ends (confirmed or not), no new change is accepted for this time, so repeated or
        /// double clicks cannot switch the screen on and off in quick succession.
        /// </summary>
        public static readonly TimeSpan PowerChangeCooldown = TimeSpan.FromSeconds(3);
    }
}
