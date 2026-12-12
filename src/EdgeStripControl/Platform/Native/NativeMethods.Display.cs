using System;
using System.Runtime.InteropServices;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>
    /// user32.dll declarations for read-only display configuration queries and device notifications.
    /// </summary>
    internal static partial class NativeMethods
    {
        /// <summary>QDC_ONLY_ACTIVE_PATHS.</summary>
        public const uint QdcOnlyActivePaths = 0x00000002;

        /// <summary>DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME.</summary>
        public const uint DisplayConfigGetSourceName = 1;

        /// <summary>DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME.</summary>
        public const uint DisplayConfigGetTargetName = 2;

        /// <summary>DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE.</summary>
        public const uint DisplayConfigModeInfoTypeSource = 1;

        /// <summary>DISPLAYCONFIG_TARGET_DEVICE_NAME_FLAGS: edidIdsValid bit.</summary>
        public const uint TargetNameFlagEdidIdsValid = 0x00000004;

        /// <summary>WM_DEVICECHANGE.</summary>
        public const int WmDeviceChange = 0x0219;

        /// <summary>DBT_DEVICEARRIVAL.</summary>
        public const int DbtDeviceArrival = 0x8000;

        /// <summary>DBT_DEVICEREMOVECOMPLETE.</summary>
        public const int DbtDeviceRemoveComplete = 0x8004;

        /// <summary>DBT_DEVTYP_DEVICEINTERFACE.</summary>
        public const int DbtDevtypDeviceInterface = 5;

        /// <summary>DEVICE_NOTIFY_WINDOW_HANDLE.</summary>
        public const uint DeviceNotifyWindowHandle = 0;

        /// <summary>Byte offset of dbcc_name in DEV_BROADCAST_DEVICEINTERFACE_W.</summary>
        public const int DeviceInterfaceNameOffset = 28;

        /// <summary>HWND_MESSAGE: parent for message-only windows.</summary>
        public static readonly IntPtr HwndMessage = new IntPtr(-3);

        /// <summary>Gets the buffer sizes needed by <see cref="QueryDisplayConfig"/>.</summary>
        /// <param name="flags">Query flags.</param>
        /// <param name="pathCount">Receives the number of paths.</param>
        /// <param name="modeCount">Receives the number of modes.</param>
        /// <returns>0 (ERROR_SUCCESS) on success.</returns>
        [DllImport("user32.dll")]
        public static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

        /// <summary>Gets the active display paths and modes.</summary>
        /// <param name="flags">Query flags.</param>
        /// <param name="pathCount">In: array length.</param>
        /// <param name="paths">Receives the paths.</param>
        /// <param name="modeCount">In: array length.</param>
        /// <param name="modes">Receives the modes.</param>
        /// <param name="currentTopologyId">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <returns>0 on success; ERROR_INSUFFICIENT_BUFFER if the configuration changed.</returns>
        [DllImport("user32.dll")]
        public static extern int QueryDisplayConfig(
            uint flags,
            ref uint pathCount,
            [Out] DisplayConfigPathInfo[] paths,
            ref uint modeCount,
            [Out] DisplayConfigModeInfo[] modes,
            IntPtr currentTopologyId);

        /// <summary>
        /// Gets the monitor name and EDID IDs of a display target.
        /// </summary>
        /// <param name="targetName">Header must be filled in by the caller.</param>
        /// <returns>0 on success.</returns>
        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigTargetDeviceName targetName);

        /// <summary>
        /// Gets the GDI device name (\\.\DISPLAYn) of a display source.
        /// </summary>
        /// <param name="sourceName">Header must be filled in by the caller.</param>
        /// <returns>0 on success.</returns>
        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSourceDeviceName sourceName);

        /// <summary>Registers a window to receive device interface arrival and removal notifications.</summary>
        /// <param name="recipient">The window handle.</param>
        /// <param name="notificationFilter">Pointer to DEV_BROADCAST_DEVICEINTERFACE_W.</param>
        /// <param name="flags"><see cref="DeviceNotifyWindowHandle"/>.</param>
        /// <returns>The notification handle, or <see cref="IntPtr.Zero"/> on failure.</returns>
        [DllImport("user32.dll", EntryPoint = "RegisterDeviceNotificationW", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr RegisterDeviceNotification(IntPtr recipient, ref DevBroadcastDeviceInterfaceFilter notificationFilter, uint flags);

        /// <summary>Unregisters a device notification handle.</summary>
        /// <param name="handle">The notification handle.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterDeviceNotification(IntPtr handle);

        /// <summary>LUID.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct Luid
        {
            /// <summary>Low part.</summary>
            public uint LowPart;

            /// <summary>High part.</summary>
            public int HighPart;
        }

        /// <summary>DISPLAYCONFIG_RATIONAL.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DisplayConfigRational
        {
            /// <summary>Numerator.</summary>
            public uint Numerator;

            /// <summary>Denominator.</summary>
            public uint Denominator;
        }

        /// <summary>DISPLAYCONFIG_PATH_SOURCE_INFO.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DisplayConfigPathSourceInfo
        {
            /// <summary>Adapter ID.</summary>
            public Luid AdapterId;

            /// <summary>Source ID.</summary>
            public uint Id;

            /// <summary>Index into the mode array.</summary>
            public uint ModeInfoIndex;

            /// <summary>Status flags.</summary>
            public uint StatusFlags;
        }

        /// <summary>DISPLAYCONFIG_PATH_TARGET_INFO.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DisplayConfigPathTargetInfo
        {
            /// <summary>Adapter ID.</summary>
            public Luid AdapterId;

            /// <summary>Target ID.</summary>
            public uint Id;

            /// <summary>Index into the mode array.</summary>
            public uint ModeInfoIndex;

            /// <summary>Output technology.</summary>
            public uint OutputTechnology;

            /// <summary>Rotation.</summary>
            public uint Rotation;

            /// <summary>Scaling.</summary>
            public uint Scaling;

            /// <summary>Refresh rate.</summary>
            public DisplayConfigRational RefreshRate;

            /// <summary>Scan line ordering.</summary>
            public uint ScanLineOrdering;

            /// <summary>Whether the target is available (BOOL).</summary>
            public int TargetAvailable;

            /// <summary>Status flags.</summary>
            public uint StatusFlags;
        }

        /// <summary>DISPLAYCONFIG_PATH_INFO.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DisplayConfigPathInfo
        {
            /// <summary>Source information.</summary>
            public DisplayConfigPathSourceInfo SourceInfo;

            /// <summary>Target information.</summary>
            public DisplayConfigPathTargetInfo TargetInfo;

            /// <summary>Path flags.</summary>
            public uint Flags;
        }

        /// <summary>DISPLAYCONFIG_MODE_INFO (64 bytes).</summary>
        [StructLayout(LayoutKind.Explicit, Size = 64)]
        public struct DisplayConfigModeInfo
        {
            /// <summary>Mode type (source, target, or desktop image).</summary>
            [FieldOffset(0)]
            public uint InfoType;

            /// <summary>Source or target ID.</summary>
            [FieldOffset(4)]
            public uint Id;

            /// <summary>Adapter ID.</summary>
            [FieldOffset(8)]
            public Luid AdapterId;

            /// <summary>Source mode width in pixels (valid when InfoType is source).</summary>
            [FieldOffset(16)]
            public uint SourceWidth;

            /// <summary>Source mode height in pixels (valid when InfoType is source).</summary>
            [FieldOffset(20)]
            public uint SourceHeight;
        }

        /// <summary>DISPLAYCONFIG_DEVICE_INFO_HEADER.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DisplayConfigDeviceInfoHeader
        {
            /// <summary>Request type.</summary>
            public uint Type;

            /// <summary>Size of the whole request structure in bytes.</summary>
            public uint Size;

            /// <summary>Adapter ID.</summary>
            public Luid AdapterId;

            /// <summary>Source or target ID.</summary>
            public uint Id;
        }

        /// <summary>DISPLAYCONFIG_TARGET_DEVICE_NAME.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DisplayConfigTargetDeviceName
        {
            /// <summary>Request header.</summary>
            public DisplayConfigDeviceInfoHeader Header;

            /// <summary>DISPLAYCONFIG_TARGET_DEVICE_NAME_FLAGS.</summary>
            public uint Flags;

            /// <summary>Output technology.</summary>
            public uint OutputTechnology;

            /// <summary>EDID manufacturer ID as stored in EDID bytes 8–9 (big-endian in the EDID).</summary>
            public ushort EdidManufactureId;

            /// <summary>EDID product code.</summary>
            public ushort EdidProductCodeId;

            /// <summary>Connector instance.</summary>
            public uint ConnectorInstance;

            /// <summary>Monitor name from EDID.</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string MonitorFriendlyDeviceName;

            /// <summary>Monitor device interface path.</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string MonitorDevicePath;
        }

        /// <summary>DISPLAYCONFIG_SOURCE_DEVICE_NAME.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DisplayConfigSourceDeviceName
        {
            /// <summary>Request header.</summary>
            public DisplayConfigDeviceInfoHeader Header;

            /// <summary>GDI device name, for example \\.\DISPLAY1.</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string ViewGdiDeviceName;
        }

        /// <summary>
        /// DEV_BROADCAST_DEVICEINTERFACE_W used as a registration filter (the name is not used).
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DevBroadcastDeviceInterfaceFilter
        {
            /// <summary>Size of this structure in bytes.</summary>
            public int Size;

            /// <summary><see cref="DbtDevtypDeviceInterface"/>.</summary>
            public int DeviceType;

            /// <summary>Reserved.</summary>
            public int Reserved;

            /// <summary>Device interface class GUID to watch.</summary>
            public Guid ClassGuid;

            /// <summary>Placeholder for the (empty) name.</summary>
            public short Name;
        }
    }
}
