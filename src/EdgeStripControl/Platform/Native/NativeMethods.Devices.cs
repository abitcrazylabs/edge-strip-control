using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EdgeStripControl.Platform.Native
{
    /// <summary>setupapi.dll and cfgmgr32.dll declarations for read-only device enumeration.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>DIGCF_PRESENT: only devices that are currently present.</summary>
        public const uint DigcfPresent = 0x00000002;

        /// <summary>DIGCF_DEVICEINTERFACE: enumerate device interfaces of the given class.</summary>
        public const uint DigcfDeviceInterface = 0x00000010;

        /// <summary>CR_SUCCESS.</summary>
        public const uint CrSuccess = 0;

        /// <summary>DEVPROP_TYPE_GUID.</summary>
        public const uint DevpropTypeGuid = 0x0000000D;

        /// <summary>MAX_DEVICE_ID_LEN (characters, without terminator).</summary>
        public const int MaxDeviceIdLength = 200;

        /// <summary>GUID_DEVINTERFACE_MONITOR.</summary>
        public static readonly Guid MonitorInterfaceGuid = new Guid("e6f07b5f-ee97-4a90-b076-33f57bf4eaa7");

        /// <summary>
        /// DEVPKEY_Device_ContainerId: identifies all device nodes of one physical device.
        /// </summary>
        public static readonly DevPropKey ContainerIdKey = new DevPropKey(new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), 2);

        /// <summary>Gets a list of present device interfaces of one class.</summary>
        /// <param name="classGuid">The device interface class GUID.</param>
        /// <param name="enumerator">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="parent">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="flags"><see cref="DigcfPresent"/> | <see cref="DigcfDeviceInterface"/>.</param>
        /// <returns>The list handle; check <see cref="SafeHandle.IsInvalid"/>.</returns>
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern SafeDeviceInfoListHandle SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr parent, uint flags);

        /// <summary>Gets one device interface from the list.</summary>
        /// <param name="deviceInfoSet">The list handle.</param>
        /// <param name="deviceInfoData">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="interfaceClassGuid">The device interface class GUID.</param>
        /// <param name="memberIndex">Zero-based index.</param>
        /// <param name="interfaceData">Receives the interface; cbSize must be set by the caller.</param>
        /// <returns><see langword="false"/> with ERROR_NO_MORE_ITEMS after the last interface.</returns>
        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiEnumDeviceInterfaces(
            SafeDeviceInfoListHandle deviceInfoSet,
            IntPtr deviceInfoData,
            ref Guid interfaceClassGuid,
            uint memberIndex,
            ref SpDeviceInterfaceData interfaceData);

        /// <summary>Gets the path and device node of a device interface.</summary>
        /// <param name="deviceInfoSet">The list handle.</param>
        /// <param name="interfaceData">The interface from <see cref="SetupDiEnumDeviceInterfaces"/>.</param>
        /// <param name="detail">Buffer for SP_DEVICE_INTERFACE_DETAIL_DATA_W, or <see cref="IntPtr.Zero"/>.</param>
        /// <param name="detailSize">Size of the buffer in bytes.</param>
        /// <param name="requiredSize">Receives the required buffer size.</param>
        /// <param name="deviceInfoData">Receives the device node; cbSize must be set by the caller.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(
            SafeDeviceInfoListHandle deviceInfoSet,
            ref SpDeviceInterfaceData interfaceData,
            IntPtr detail,
            int detailSize,
            out int requiredSize,
            ref SpDevinfoData deviceInfoData);

        /// <summary>Frees a device information list.</summary>
        /// <param name="deviceInfoSet">The raw list handle.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        /// <summary>Reads a device node property (used only for DEVPKEY_Device_ContainerId).</summary>
        /// <param name="devInst">The device node.</param>
        /// <param name="propertyKey">The property key.</param>
        /// <param name="propertyType">Receives the property type.</param>
        /// <param name="buffer">Receives the property value.</param>
        /// <param name="bufferSize">In: buffer size in bytes.</param>
        /// <param name="flags">Must be 0.</param>
        /// <returns><see cref="CrSuccess"/> on success.</returns>
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_PropertyW", CharSet = CharSet.Unicode)]
        public static extern uint CM_Get_DevNode_Property(
            uint devInst,
            ref DevPropKey propertyKey,
            out uint propertyType,
            byte[] buffer,
            ref uint bufferSize,
            uint flags);

        /// <summary>Gets the parent device node.</summary>
        /// <param name="parent">Receives the parent device node.</param>
        /// <param name="devInst">The device node.</param>
        /// <param name="flags">Must be 0.</param>
        /// <returns><see cref="CrSuccess"/> on success.</returns>
        [DllImport("cfgmgr32.dll")]
        public static extern uint CM_Get_Parent(out uint parent, uint devInst, uint flags);

        /// <summary>Gets the device instance ID of a device node.</summary>
        /// <param name="devInst">The device node.</param>
        /// <param name="buffer">Receives the null-terminated ID.</param>
        /// <param name="bufferLength">Buffer length in characters.</param>
        /// <param name="flags">Must be 0.</param>
        /// <returns><see cref="CrSuccess"/> on success.</returns>
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_IDW", CharSet = CharSet.Unicode)]
        public static extern uint CM_Get_Device_ID(uint devInst, [Out] char[] buffer, int bufferLength, uint flags);

        /// <summary>
        /// DEVPROPKEY.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DevPropKey
        {
            /// <summary>Property set GUID.</summary>
            public Guid FormatId;

            /// <summary>Property identifier within the set.</summary>
            public uint PropertyId;

            /// <summary>Initializes a new instance of the <see cref="DevPropKey"/> struct.</summary>
            /// <param name="formatId">Property set GUID.</param>
            /// <param name="propertyId">Property identifier.</param>
            public DevPropKey(Guid formatId, uint propertyId)
            {
                FormatId = formatId;
                PropertyId = propertyId;
            }
        }

        /// <summary>
        /// SP_DEVICE_INTERFACE_DATA.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct SpDeviceInterfaceData
        {
            /// <summary>Size of this structure in bytes.</summary>
            public int Size;

            /// <summary>Interface class GUID.</summary>
            public Guid InterfaceClassGuid;

            /// <summary>Interface flags.</summary>
            public uint Flags;

            /// <summary>Reserved.</summary>
            public IntPtr Reserved;
        }

        /// <summary>
        /// SP_DEVINFO_DATA.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct SpDevinfoData
        {
            /// <summary>Size of this structure in bytes.</summary>
            public int Size;

            /// <summary>Device setup class GUID.</summary>
            public Guid ClassGuid;

            /// <summary>Device node handle for CfgMgr32 functions.</summary>
            public uint DevInst;

            /// <summary>Reserved.</summary>
            public IntPtr Reserved;
        }
    }

    /// <summary>
    /// Owns a SetupAPI device information list and frees it with SetupDiDestroyDeviceInfoList.
    /// </summary>
    internal sealed class SafeDeviceInfoListHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="SafeDeviceInfoListHandle"/> class.</summary>
        public SafeDeviceInfoListHandle()
            : base(ownsHandle: true)
        {
        }

        /// <inheritdoc />
        protected override bool ReleaseHandle()
        {
            return NativeMethods.SetupDiDestroyDeviceInfoList(handle);
        }
    }
}
