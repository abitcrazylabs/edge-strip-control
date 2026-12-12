using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using EdgeStripControl.Platform.Native;
using Microsoft.Win32.SafeHandles;

namespace EdgeStripControl.Platform.Discovery
{
    /// <summary>
    /// A present device interface: its path and the device node it belongs to.
    /// </summary>
    internal readonly struct DeviceInterfaceEntry
    {
        /// <summary>Initializes a new instance of the <see cref="DeviceInterfaceEntry"/> struct.</summary>
        /// <param name="path">The device interface path.</param>
        /// <param name="devInst">The device node handle.</param>
        public DeviceInterfaceEntry(string path, uint devInst)
        {
            Path = path;
            DevInst = devInst;
        }

        /// <summary>Gets the device interface path (memory only).</summary>
        public string Path { get; }

        /// <summary>Gets the device node handle.</summary>
        public uint DevInst { get; }
    }

    /// <summary>
    /// Capabilities of a HID collection, read without sending anything to the device.
    /// </summary>
    internal readonly struct HidCollectionInfo
    {
        /// <summary>Initializes a new instance of the <see cref="HidCollectionInfo"/> struct.</summary>
        /// <param name="vendorId">USB vendor ID.</param>
        /// <param name="productId">USB product ID.</param>
        /// <param name="usagePage">Top-level usage page.</param>
        /// <param name="usage">Top-level usage.</param>
        /// <param name="inputReportLength">Input report length in bytes.</param>
        /// <param name="outputReportLength">Output report length in bytes.</param>
        public HidCollectionInfo(ushort vendorId, ushort productId, ushort usagePage, ushort usage, int inputReportLength, int outputReportLength)
        {
            VendorId = vendorId;
            ProductId = productId;
            UsagePage = usagePage;
            Usage = usage;
            InputReportLength = inputReportLength;
            OutputReportLength = outputReportLength;
        }

        /// <summary>Gets the USB vendor ID.</summary>
        public ushort VendorId { get; }

        /// <summary>Gets the USB product ID.</summary>
        public ushort ProductId { get; }

        /// <summary>Gets the top-level usage page.</summary>
        public ushort UsagePage { get; }

        /// <summary>Gets the top-level usage.</summary>
        public ushort Usage { get; }

        /// <summary>Gets the input report length in bytes.</summary>
        public int InputReportLength { get; }

        /// <summary>Gets the output report length in bytes.</summary>
        public int OutputReportLength { get; }
    }

    /// <summary>
    /// Read-only device enumeration helpers built on SetupAPI, CfgMgr32, and hid.dll.
    /// </summary>
    internal static class DeviceInterfaces
    {
        /// <summary>
        /// Lists present device interfaces of one interface class.
        /// </summary>
        /// <param name="interfaceClass">The device interface class GUID.</param>
        /// <returns>The interfaces; empty if the list cannot be read.</returns>
        public static List<DeviceInterfaceEntry> List(Guid interfaceClass)
        {
            var result = new List<DeviceInterfaceEntry>();
            using (SafeDeviceInfoListHandle list = NativeMethods.SetupDiGetClassDevs(
                ref interfaceClass,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.DigcfPresent | NativeMethods.DigcfDeviceInterface))
            {
                if (list.IsInvalid)
                {
                    return result;
                }

                for (uint index = 0; ; index++)
                {
                    var interfaceData = new NativeMethods.SpDeviceInterfaceData { Size = Marshal.SizeOf<NativeMethods.SpDeviceInterfaceData>() };
                    if (!NativeMethods.SetupDiEnumDeviceInterfaces(list, IntPtr.Zero, ref interfaceClass, index, ref interfaceData))
                    {
                        break;
                    }

                    string? path = GetInterfacePath(list, ref interfaceData, out uint devInst);
                    if (path is not null)
                    {
                        result.Add(new DeviceInterfaceEntry(path, devInst));
                    }
                }
            }

            return result;
        }

        /// <summary>Reads the attributes and capabilities of a HID collection.</summary>
        /// <param name="devicePath">The HID interface path.</param>
        /// <param name="info">Receives the information on success.</param>
        /// <returns><see langword="true"/> on success.</returns>
        public static bool TryGetHidInfo(string devicePath, out HidCollectionInfo info)
        {
            info = default;
            using (SafeFileHandle handle = NativeMethods.CreateFile(
                devicePath,
                0,
                NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
                IntPtr.Zero,
                NativeMethods.OpenExisting,
                0,
                IntPtr.Zero))
            {
                if (handle.IsInvalid)
                {
                    return false;
                }

                var attributes = new NativeMethods.HiddAttributes { Size = Marshal.SizeOf<NativeMethods.HiddAttributes>() };
                if (!NativeMethods.HidD_GetAttributes(handle, ref attributes))
                {
                    return false;
                }

                if (!NativeMethods.HidD_GetPreparsedData(handle, out IntPtr preparsed))
                {
                    return false;
                }

                try
                {
                    if (NativeMethods.HidP_GetCaps(preparsed, out NativeMethods.HidpCaps caps) != NativeMethods.HidpStatusSuccess)
                    {
                        return false;
                    }

                    info = new HidCollectionInfo(
                        attributes.VendorId,
                        attributes.ProductId,
                        caps.UsagePage,
                        caps.Usage,
                        caps.InputReportByteLength,
                        caps.OutputReportByteLength);
                    return true;
                }
                finally
                {
                    NativeMethods.HidD_FreePreparsedData(preparsed);
                }
            }
        }

        /// <summary>Reads the HID serial number string of a device.</summary>
        /// <param name="devicePath">The HID device interface path.</param>
        /// <returns>The serial number, or <see langword="null"/> if the device reports none.</returns>
        public static string? TryGetSerialNumber(string devicePath)
        {
            using (SafeFileHandle handle = NativeMethods.CreateFile(
                devicePath,
                0,
                NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
                IntPtr.Zero,
                NativeMethods.OpenExisting,
                0,
                IntPtr.Zero))
            {
                if (handle.IsInvalid)
                {
                    return null;
                }

                // 127 UTF-16 characters (USB string descriptor limit) plus the terminator.
                var buffer = new byte[256];
                if (!NativeMethods.HidD_GetSerialNumberString(handle, buffer, buffer.Length))
                {
                    return null;
                }

                string text = Encoding.Unicode.GetString(buffer);
                int end = text.IndexOf('\0');
                string serial = (end < 0 ? text : text.Substring(0, end)).Trim();
                return serial.Length == 0 ? null : serial;
            }
        }

        /// <summary>Reads the container ID of a device node.</summary>
        /// <param name="devInst">The device node.</param>
        /// <returns>The container ID, or <see langword="null"/> if unavailable.</returns>
        public static Guid? GetContainerId(uint devInst)
        {
            NativeMethods.DevPropKey key = NativeMethods.ContainerIdKey;
            var buffer = new byte[16];
            uint size = (uint)buffer.Length;
            uint result = NativeMethods.CM_Get_DevNode_Property(devInst, ref key, out uint type, buffer, ref size, 0);
            if (result != NativeMethods.CrSuccess || type != NativeMethods.DevpropTypeGuid || size != 16)
            {
                return null;
            }

            var id = new Guid(buffer);
            return id == Guid.Empty ? null : id;
        }

        /// <summary>Finds the USB hub that the physical USB device of a device node is attached to.</summary>
        /// <param name="devInst">A device node of the USB device (for example its HID collection).</param>
        /// <returns>The hub's instance ID (memory only), or <see langword="null"/> if not found.</returns>
        public static string? GetUsbHubInstanceId(uint devInst)
        {
            uint current = devInst;
            for (int depth = 0; depth < 8; depth++)
            {
                string? id = GetInstanceId(current);
                if (id is null)
                {
                    return null;
                }

                bool isUsbDevice = id.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase)
                    && id.IndexOf("&MI_", StringComparison.OrdinalIgnoreCase) < 0;
                if (isUsbDevice)
                {
                    return NativeMethods.CM_Get_Parent(out uint hub, current, 0) == NativeMethods.CrSuccess ? GetInstanceId(hub) : null;
                }

                if (NativeMethods.CM_Get_Parent(out uint parent, current, 0) != NativeMethods.CrSuccess)
                {
                    return null;
                }

                current = parent;
            }

            return null;
        }

        private static string? GetInstanceId(uint devInst)
        {
            var buffer = new char[NativeMethods.MaxDeviceIdLength + 1];
            if (NativeMethods.CM_Get_Device_ID(devInst, buffer, buffer.Length, 0) != NativeMethods.CrSuccess)
            {
                return null;
            }

            int length = Array.IndexOf(buffer, '\0');
            return new string(buffer, 0, length < 0 ? buffer.Length : length);
        }

        private static string? GetInterfacePath(SafeDeviceInfoListHandle list, ref NativeMethods.SpDeviceInterfaceData interfaceData, out uint devInst)
        {
            devInst = 0;
            var devInfo = new NativeMethods.SpDevinfoData { Size = Marshal.SizeOf<NativeMethods.SpDevinfoData>() };
            NativeMethods.SetupDiGetDeviceInterfaceDetail(list, ref interfaceData, IntPtr.Zero, 0, out int required, ref devInfo);
            if (Marshal.GetLastWin32Error() != NativeMethods.ErrorInsufficientBuffer || required <= 0)
            {
                return null;
            }

            IntPtr buffer = Marshal.AllocHGlobal(required);
            try
            {
                // SP_DEVICE_INTERFACE_DETAIL_DATA_W.cbSize is the size of the fixed part:
                // 8 on 64-bit (alignment), 6 on 32-bit (DWORD + one WCHAR).
                Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
                if (!NativeMethods.SetupDiGetDeviceInterfaceDetail(list, ref interfaceData, buffer, required, out _, ref devInfo))
                {
                    return null;
                }

                devInst = devInfo.DevInst;
                return Marshal.PtrToStringUni(IntPtr.Add(buffer, 4));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
