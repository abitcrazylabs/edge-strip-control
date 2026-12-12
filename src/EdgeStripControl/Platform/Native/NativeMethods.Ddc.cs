using System;
using System.Runtime.InteropServices;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>Monitor enumeration (user32.dll) and the Monitor Configuration API (dxva2.dll) for DDC/CI.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Callback for <see cref="EnumDisplayMonitors"/>.</summary>
        /// <param name="monitor">The display monitor handle (HMONITOR).</param>
        /// <param name="deviceContext">Not used (no device context is passed).</param>
        /// <param name="monitorRect">Pointer to the monitor rectangle (not used).</param>
        /// <param name="data">Application data (not used).</param>
        /// <returns><see langword="true"/> to continue the enumeration.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public delegate bool MonitorEnumProc(IntPtr monitor, IntPtr deviceContext, IntPtr monitorRect, IntPtr data);

        /// <summary>Enumerates the display monitors of the desktop.</summary>
        /// <param name="deviceContext">Must be <see cref="IntPtr.Zero"/> (whole virtual screen).</param>
        /// <param name="clip">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="callback">Called once per monitor.</param>
        /// <param name="data">Application data.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumDisplayMonitors(IntPtr deviceContext, IntPtr clip, MonitorEnumProc callback, IntPtr data);

        /// <summary>Gets the GDI device name and bounds of a display monitor.</summary>
        /// <param name="monitor">The display monitor handle.</param>
        /// <param name="info">Receives the information; <see cref="MonitorInfoEx.Size"/> must be set.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx info);

        /// <summary>
        /// Gets the number of physical monitors of a display monitor (more than one when duplicated).
        /// </summary>
        /// <param name="monitor">The display monitor handle.</param>
        /// <param name="count">Receives the number of physical monitors.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);

        /// <summary>Opens the physical monitors of a display monitor.</summary>
        /// <param name="monitor">The display monitor handle.</param>
        /// <param name="count">Length of <paramref name="physicalMonitors"/>.</param>
        /// <param name="physicalMonitors">Receives the physical monitor handles.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, [Out] PhysicalMonitor[] physicalMonitors);

        /// <summary>Releases physical monitor handles.</summary>
        /// <param name="count">Length of <paramref name="physicalMonitors"/>.</param>
        /// <param name="physicalMonitors">The handles to release.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyPhysicalMonitors(uint count, [In] PhysicalMonitor[] physicalMonitors);

        /// <summary>Reads a VCP feature through DDC/CI.</summary>
        /// <param name="physicalMonitor">The physical monitor handle.</param>
        /// <param name="vcpCode">The VCP code.</param>
        /// <param name="codeType">Receives the VCP code type (momentary or set parameter).</param>
        /// <param name="currentValue">Receives the current value.</param>
        /// <param name="maximumValue">Receives the maximum value.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr physicalMonitor, byte vcpCode, out uint codeType, out uint currentValue, out uint maximumValue);

        /// <summary>Writes a VCP feature through DDC/CI.</summary>
        /// <param name="physicalMonitor">The physical monitor handle.</param>
        /// <param name="vcpCode">The VCP code.</param>
        /// <param name="newValue">The value.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("dxva2.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetVCPFeature(IntPtr physicalMonitor, byte vcpCode, uint newValue);

        /// <summary>RECT.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct NativeRect
        {
            /// <summary>Left edge.</summary>
            public int Left;

            /// <summary>Top edge.</summary>
            public int Top;

            /// <summary>Right edge.</summary>
            public int Right;

            /// <summary>Bottom edge.</summary>
            public int Bottom;
        }

        /// <summary>MONITORINFOEXW.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MonitorInfoEx
        {
            /// <summary>Size of this structure in bytes.</summary>
            public int Size;

            /// <summary>Monitor rectangle.</summary>
            public NativeRect Monitor;

            /// <summary>Work area rectangle.</summary>
            public NativeRect WorkArea;

            /// <summary>Flags (MONITORINFOF_PRIMARY).</summary>
            public uint Flags;

            /// <summary>GDI device name, for example \\.\DISPLAY2.</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
        }

        /// <summary>PHYSICAL_MONITOR.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct PhysicalMonitor
        {
            /// <summary>Physical monitor handle.</summary>
            public IntPtr Handle;

            /// <summary>Description of the physical monitor.</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Description;
        }
    }
}
