using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Platform.Discovery;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.Ddc
{
    /// <summary>DDC/CI through the Windows Monitor Configuration API.</summary>
    internal sealed class DdcPowerController : IPowerController
    {
        /// <inheritdoc />
        public IReadOnlyList<MonitorInfo> GetActiveMonitors()
        {
            // The container ID comparison is not used for DDC/CI.
            return DisplayQueries.GetActiveMonitors(null).AsReadOnly();
        }

        /// <inheritdoc />
        public DdcReading Read(string gdiName, byte vcpCode)
        {
            if (DdcRequests.CheckRead(vcpCode) != DdcCheckResult.Allowed)
            {
                return DdcReading.Failure(DdcStatus.Rejected);
            }

            uint value = 0;
            DdcStatus status = WithPhysicalMonitor(gdiName, handle =>
                NativeMethods.GetVCPFeatureAndVCPFeatureReply(handle, vcpCode, out _, out value, out _) ? DdcStatus.Ok : DdcStatus.NoResponse);
            return status == DdcStatus.Ok ? DdcReading.Success(value) : DdcReading.Failure(status);
        }

        /// <inheritdoc />
        public DdcStatus Write(string gdiName, byte vcpCode, byte value)
        {
            if (DdcRequests.CheckWrite(vcpCode, value) != DdcCheckResult.Allowed)
            {
                return DdcStatus.Rejected;
            }

            return WithPhysicalMonitor(gdiName, handle =>
                NativeMethods.SetVCPFeature(handle, vcpCode, value) ? DdcStatus.Ok : DdcStatus.NoResponse);
        }

        private static DdcStatus WithPhysicalMonitor(string gdiName, Func<IntPtr, DdcStatus> request)
        {
            IntPtr monitor = FindMonitor(gdiName);
            if (monitor == IntPtr.Zero)
            {
                return DdcStatus.MonitorNotFound;
            }

            // A duplicated (cloned) display has more than one physical monitor; which one is the EDGE is unknown.
            if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out uint count) || count != 1)
            {
                return DdcStatus.MonitorNotFound;
            }

            var physical = new NativeMethods.PhysicalMonitor[1];
            if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(monitor, 1, physical))
            {
                return DdcStatus.NoResponse;
            }

            try
            {
                return request(physical[0].Handle);
            }
            finally
            {
                NativeMethods.DestroyPhysicalMonitors(1, physical);
            }
        }

        private static IntPtr FindMonitor(string gdiName)
        {
            if (string.IsNullOrEmpty(gdiName))
            {
                return IntPtr.Zero;
            }

            IntPtr found = IntPtr.Zero;
            NativeMethods.MonitorEnumProc callback = (monitor, _, _, _) =>
            {
                var info = new NativeMethods.MonitorInfoEx { Size = Marshal.SizeOf<NativeMethods.MonitorInfoEx>() };
                if (NativeMethods.GetMonitorInfo(monitor, ref info)
                    && string.Equals(info.DeviceName, gdiName, StringComparison.OrdinalIgnoreCase))
                {
                    found = monitor;
                    return false;
                }

                return true;
            };

            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);

            // The callback must stay alive until the enumeration has returned.
            GC.KeepAlive(callback);
            return found;
        }
    }
}
