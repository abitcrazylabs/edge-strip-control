using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Pairing;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.Discovery
{
    /// <summary>
    /// Finds the XENEON EDGE control channel, its touch screen, and its monitor using only read-only Windows queries.
    /// </summary>
    internal sealed class EdgeDeviceLocator : IEdgeDeviceLocator
    {
        /// <summary>HID usage page for digitizers.</summary>
        private const ushort DigitizerUsagePage = 0x0D;

        /// <summary>HID usage for touch screens.</summary>
        private const ushort TouchScreenUsage = 0x04;

        /// <inheritdoc />
        public DiscoveryResult Locate()
        {
            NativeMethods.HidD_GetHidGuid(out Guid hidGuid);
            List<DeviceInterfaceEntry> hidInterfaces = DeviceInterfaces.List(hidGuid);

            var channelEntries = new List<KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>>();
            int rejected = 0;
            var touchScreens = new List<KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>>();

            foreach (DeviceInterfaceEntry entry in hidInterfaces)
            {
                bool vidPidInPath = DevicePaths.HasSupportedVidPid(entry.Path);
                if (!DeviceInterfaces.TryGetHidInfo(entry.Path, out HidCollectionInfo info))
                {
                    rejected += vidPidInPath ? 1 : 0;
                    continue;
                }

                if (IsSupportedVidPid(info))
                {
                    if (IsControlChannel(info))
                    {
                        channelEntries.Add(new KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>(entry, info));
                    }
                    else
                    {
                        rejected++;
                    }
                }
                else if (info.UsagePage == DigitizerUsagePage && info.Usage == TouchScreenUsage)
                {
                    touchScreens.Add(new KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>(entry, info));
                }
            }

            // Each unit gets its own touch screen.
            var channels = new List<ControlChannelInfo>();
            foreach (KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo> channel in channelEntries)
            {
                DeviceInterfaceEntry entry = channel.Key;
                HidCollectionInfo info = channel.Value;

                // The unit is identified by its serial number; without one, by its device path
                // (then a different USB port counts as a different unit).
                string? serial = DeviceInterfaces.TryGetSerialNumber(entry.Path);
                string identity = serial is not null ? "serial:" + serial : "path:" + entry.Path.ToUpperInvariant();
                TouchPairing touch = PairTouch(touchScreens, DeviceInterfaces.GetContainerId(entry.DevInst), DeviceInterfaces.GetUsbHubInstanceId(entry.DevInst));
                channels.Add(new ControlChannelInfo(entry.Path, info.ProductId, info.UsagePage, info.Usage, info.InputReportLength, info.OutputReportLength, identity, serial is not null, touch));
            }

            // The monitor container check is only meaningful when exactly one control channel exists.
            Guid? containerId = channelEntries.Count == 1 ? DeviceInterfaces.GetContainerId(channelEntries[0].Key.DevInst) : null;
            List<MonitorInfo> monitors = DisplayQueries.GetActiveMonitors(containerId);
            MonitorCandidates candidates = MonitorPairing.FindCandidates(monitors);
            int monitorIndex = candidates.UniqueIndex;
            PairingMethod monitorMethod = monitorIndex >= 0 ? candidates.Method : PairingMethod.None;

            return new DiscoveryResult(channels.AsReadOnly(), rejected, touchScreens.Count, monitors.AsReadOnly(), monitorMethod, monitorIndex);
        }

        private static bool IsSupportedVidPid(HidCollectionInfo info)
        {
            if (info.VendorId != EdgeProtocol.VendorId)
            {
                return false;
            }

            foreach (ushort productId in EdgeProtocol.SupportedProductIds)
            {
                if (info.ProductId == productId)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsControlChannel(HidCollectionInfo info)
        {
            return info.UsagePage == EdgeProtocol.ControlUsagePage
                && info.OutputReportLength == EdgeProtocol.ReportLength
                && info.InputReportLength == EdgeProtocol.ReportLength;
        }

        private static TouchPairing PairTouch(List<KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>> touchScreens, Guid? containerId, string? hubId)
        {
            KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>? byContainer = null;
            KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>? byHub = null;
            int containerMatches = 0;
            int hubMatches = 0;

            foreach (KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo> touch in touchScreens)
            {
                if (containerId.HasValue && DeviceInterfaces.GetContainerId(touch.Key.DevInst) == containerId)
                {
                    containerMatches++;
                    byContainer ??= touch;
                }

                if (hubId is not null
                    && string.Equals(DeviceInterfaces.GetUsbHubInstanceId(touch.Key.DevInst), hubId, StringComparison.OrdinalIgnoreCase))
                {
                    hubMatches++;
                    byHub ??= touch;
                }
            }

            // A method is only trusted when it identifies exactly one touch screen.
            PairingMethod method = PairingMethod.None;
            KeyValuePair<DeviceInterfaceEntry, HidCollectionInfo>? match = null;
            if (containerMatches == 1)
            {
                method = PairingMethod.ContainerId;
                match = byContainer;
            }
            else if (hubMatches == 1)
            {
                method = PairingMethod.UsbHub;
                match = byHub;
            }

            return new TouchPairing(
                touchScreens.Count,
                method,
                match?.Key.Path,
                match?.Value.VendorId ?? 0,
                match?.Value.ProductId ?? 0,
                containerMatches > 0,
                hubMatches > 0);
        }
    }
}
