using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>hid.dll declarations.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>HIDP_STATUS_SUCCESS.</summary>
        public const int HidpStatusSuccess = 0x00110000;

        /// <summary>
        /// Gets the device interface class GUID for HID collections (GUID_DEVINTERFACE_HID).
        /// </summary>
        /// <param name="hidGuid">Receives the GUID.</param>
        [DllImport("hid.dll")]
        public static extern void HidD_GetHidGuid(out Guid hidGuid);

        /// <summary>Gets the vendor ID, product ID, and version of a HID collection.</summary>
        /// <param name="device">A handle opened with any access (0 is enough).</param>
        /// <param name="attributes">Receives the attributes; Size must be set by the caller.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("hid.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool HidD_GetAttributes(SafeFileHandle device, ref HiddAttributes attributes);

        /// <summary>Gets the preparsed data of a HID collection.</summary>
        /// <param name="device">A handle opened with any access (0 is enough).</param>
        /// <param name="preparsedData">Receives the preparsed data pointer.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("hid.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr preparsedData);

        /// <summary>Frees preparsed data returned by <see cref="HidD_GetPreparsedData"/>.</summary>
        /// <param name="preparsedData">The preparsed data pointer.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

        /// <summary>
        /// Reads the serial number string of a HID device (UTF-16, null-terminated, at most 4093 bytes per the
        /// Windows documentation; 127 characters is the USB string descriptor limit).
        /// </summary>
        /// <param name="device">An open handle to the HID collection (no access rights needed).</param>
        /// <param name="buffer">Receives the string.</param>
        /// <param name="bufferLength">Size of <paramref name="buffer"/> in bytes.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("hid.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool HidD_GetSerialNumberString(SafeFileHandle device, [Out] byte[] buffer, int bufferLength);

        /// <summary>Deletes all pending input reports in the collection's input queue.</summary>
        /// <param name="device">A handle opened with read access.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("hid.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool HidD_FlushQueue(SafeFileHandle device);

        /// <summary>Gets the top-level collection capabilities (usage page, usage, report lengths).</summary>
        /// <param name="preparsedData">The preparsed data pointer.</param>
        /// <param name="capabilities">Receives the capabilities.</param>
        /// <returns><see cref="HidpStatusSuccess"/> on success.</returns>
        [DllImport("hid.dll")]
        public static extern int HidP_GetCaps(IntPtr preparsedData, out HidpCaps capabilities);

        /// <summary>
        /// HIDD_ATTRIBUTES.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct HiddAttributes
        {
            /// <summary>Size of this structure in bytes.</summary>
            public int Size;

            /// <summary>USB vendor ID.</summary>
            public ushort VendorId;

            /// <summary>USB product ID.</summary>
            public ushort ProductId;

            /// <summary>Device version number.</summary>
            public ushort VersionNumber;
        }

        /// <summary>HIDP_CAPS (64 bytes).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct HidpCaps
        {
            /// <summary>Top-level collection usage.</summary>
            public ushort Usage;

            /// <summary>Top-level collection usage page.</summary>
            public ushort UsagePage;

            /// <summary>Input report length in bytes, including the report ID.</summary>
            public ushort InputReportByteLength;

            /// <summary>Output report length in bytes, including the report ID.</summary>
            public ushort OutputReportByteLength;

            /// <summary>Feature report length in bytes, including the report ID.</summary>
            public ushort FeatureReportByteLength;

            /// <summary>Reserved by Windows.</summary>
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;

            /// <summary>Remaining capability counts (not used).</summary>
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
            public ushort[] Counts;
        }
    }
}
