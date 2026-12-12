using System;
using System.Runtime.InteropServices;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>Raw Input (user32.dll) and HID report parsing (hid.dll) declarations for touch input.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>WM_INPUT: a Raw Input report is ready.</summary>
        public const int WmInput = 0x00FF;

        /// <summary>RID_INPUT: GetRawInputData returns the whole RAWINPUT structure.</summary>
        public const uint RidInput = 0x10000003;

        /// <summary>RIDI_DEVICENAME: GetRawInputDeviceInfo returns the device interface path (size in characters).</summary>
        public const uint RidiDeviceName = 0x20000007;

        /// <summary>RIDI_PREPARSEDDATA: GetRawInputDeviceInfo returns the HID preparsed data (size in bytes).</summary>
        public const uint RidiPreparsedData = 0x20000005;

        /// <summary>RIDEV_REMOVE: stop receiving the given usage (the target window must be zero).</summary>
        public const uint RidevRemove = 0x00000001;

        /// <summary>RIDEV_INPUTSINK: receive input also when the program is not in the foreground.</summary>
        public const uint RidevInputSink = 0x00000100;

        /// <summary>RIM_TYPEHID: the report comes from a HID device other than a keyboard or mouse.</summary>
        public const uint RimTypeHid = 2;

        /// <summary>
        /// Offset of hDevice in RAWINPUTHEADER (after the DWORDs dwType and dwSize), on 32- and 64-bit Windows.
        /// </summary>
        public const int RawInputHeaderDeviceOffset = 8;

        /// <summary>HidP_Input: the HIDP_REPORT_TYPE of input reports.</summary>
        public const int HidpInput = 0;

        /// <summary>Size of HIDP_VALUE_CAPS in bytes (same on 32- and 64-bit Windows).</summary>
        public const int HidpValueCapsSize = 72;

        /// <summary>Offset of UsagePage (USHORT) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsUsagePageOffset = 0;

        /// <summary>Offset of LinkCollection (USHORT) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsLinkCollectionOffset = 6;

        /// <summary>Offset of IsRange (BOOLEAN) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsIsRangeOffset = 12;

        /// <summary>Offset of BitSize (USHORT) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsBitSizeOffset = 18;

        /// <summary>Offset of LogicalMin (LONG) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsLogicalMinOffset = 40;

        /// <summary>Offset of LogicalMax (LONG) in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsLogicalMaxOffset = 44;

        /// <summary>Offset of NotRange.Usage, or Range.UsageMin when IsRange is set (USHORT), in HIDP_VALUE_CAPS.</summary>
        public const int ValueCapsUsageOffset = 56;

        /// <summary>Offset of Range.UsageMax (USHORT) in HIDP_VALUE_CAPS (only when IsRange is set).</summary>
        public const int ValueCapsUsageMaxOffset = 58;

        /// <summary>
        /// Index of NumberInputValueCaps in <see cref="HidpCaps.Counts"/> (HIDP_CAPS: NumberLinkCollectionNodes,
        /// NumberInputButtonCaps, NumberInputValueCaps, …).
        /// </summary>
        public const int CapsInputValueCapsIndex = 2;

        /// <summary>Registers or removes Raw Input for device usages.</summary>
        /// <param name="devices">The usages to register or remove.</param>
        /// <param name="count">Number of entries in <paramref name="devices"/>.</param>
        /// <param name="size">Size of <see cref="RawInputDevice"/> in bytes.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterRawInputDevices([In] RawInputDevice[] devices, uint count, uint size);

        /// <summary>Copies a Raw Input report.</summary>
        /// <param name="rawInput">The lParam of WM_INPUT.</param>
        /// <param name="command"><see cref="RidInput"/>.</param>
        /// <param name="data">The buffer, or <see langword="null"/> to query the size.</param>
        /// <param name="size">In: buffer size; out: required size.</param>
        /// <param name="headerSize">Size of RAWINPUTHEADER in bytes.</param>
        /// <returns>The number of bytes copied, or uint.MaxValue on error.</returns>
        [DllImport("user32.dll")]
        public static extern uint GetRawInputData(IntPtr rawInput, uint command, [Out] byte[]? data, ref uint size, uint headerSize);

        /// <summary>Gets information about a Raw Input device.</summary>
        /// <param name="device">The device handle from RAWINPUTHEADER.</param>
        /// <param name="command"><see cref="RidiDeviceName"/> or <see cref="RidiPreparsedData"/>.</param>
        /// <param name="data">The buffer, or <see cref="IntPtr.Zero"/> to query the size.</param>
        /// <param name="size">In: buffer size; out: required size.</param>
        /// <returns>The number of characters or bytes copied, or uint.MaxValue on error.</returns>
        [DllImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW", CharSet = CharSet.Unicode)]
        public static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, IntPtr data, ref uint size);

        /// <summary>Gets the value capabilities of a HID collection.</summary>
        /// <param name="reportType"><see cref="HidpInput"/>.</param>
        /// <param name="valueCaps">Receives HIDP_VALUE_CAPS entries of <see cref="HidpValueCapsSize"/> bytes each.</param>
        /// <param name="valueCapsLength">In: number of entries the buffer holds; out: number written.</param>
        /// <param name="preparsedData">The preparsed data.</param>
        /// <returns><see cref="HidpStatusSuccess"/> on success.</returns>
        [DllImport("hid.dll")]
        public static extern int HidP_GetValueCaps(int reportType, [Out] byte[] valueCaps, ref ushort valueCapsLength, IntPtr preparsedData);

        /// <summary>Reads one value (for example X or Contact ID) from a report.</summary>
        /// <param name="reportType"><see cref="HidpInput"/>.</param>
        /// <param name="usagePage">The usage page of the value.</param>
        /// <param name="linkCollection">The link collection (finger) that contains the value.</param>
        /// <param name="usage">The usage of the value.</param>
        /// <param name="usageValue">Receives the raw value.</param>
        /// <param name="preparsedData">The preparsed data.</param>
        /// <param name="report">The report, including the report ID.</param>
        /// <param name="reportLength">The report length (the collection's input report length).</param>
        /// <returns><see cref="HidpStatusSuccess"/> on success.</returns>
        [DllImport("hid.dll")]
        public static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage, out uint usageValue, IntPtr preparsedData, [In] byte[] report, uint reportLength);

        /// <summary>Lists the buttons (for example Tip Switch) that are on in a report.</summary>
        /// <param name="reportType"><see cref="HidpInput"/>.</param>
        /// <param name="usagePage">The usage page of the buttons.</param>
        /// <param name="linkCollection">The link collection (finger) that contains the buttons.</param>
        /// <param name="usageList">Receives the usages that are on.</param>
        /// <param name="usageLength">In: size of <paramref name="usageList"/>; out: number written.</param>
        /// <param name="preparsedData">The preparsed data.</param>
        /// <param name="report">The report, including the report ID.</param>
        /// <param name="reportLength">The report length (the collection's input report length).</param>
        /// <returns><see cref="HidpStatusSuccess"/> on success.</returns>
        [DllImport("hid.dll")]
        public static extern int HidP_GetUsages(int reportType, ushort usagePage, ushort linkCollection, [Out] ushort[] usageList, ref uint usageLength, IntPtr preparsedData, [In] byte[] report, uint reportLength);

        /// <summary>
        /// RAWINPUTDEVICE.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct RawInputDevice
        {
            /// <summary>Top-level collection usage page.</summary>
            public ushort UsagePage;

            /// <summary>Top-level collection usage.</summary>
            public ushort Usage;

            /// <summary>RIDEV_* flags.</summary>
            public uint Flags;

            /// <summary>The window that receives WM_INPUT; zero with <see cref="RidevRemove"/>.</summary>
            public IntPtr Target;
        }
    }
}
