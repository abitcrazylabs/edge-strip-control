using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.Discovery
{
    /// <summary>
    /// Read-only queries of the active Windows display configuration.
    /// </summary>
    internal static class DisplayQueries
    {
        /// <summary>Attempts when the configuration changes between the size query and the data query.</summary>
        private const int MaxQueryAttempts = 3;

        /// <summary>DISPLAYCONFIG_ROTATION_IDENTITY.</summary>
        private const uint RotationIdentity = 1;

        /// <summary>DISPLAYCONFIG_ROTATION_ROTATE90 (clockwise).</summary>
        private const uint Rotation90 = 2;

        /// <summary>DISPLAYCONFIG_ROTATION_ROTATE180.</summary>
        private const uint Rotation180 = 3;

        /// <summary>DISPLAYCONFIG_ROTATION_ROTATE270 (clockwise).</summary>
        private const uint Rotation270 = 4;

        /// <summary>
        /// Lists the active monitors with their EDID model IDs, GDI names, device interface paths, current
        /// resolution, and rotation.
        /// </summary>
        /// <param name="controlContainerId">The control channel's container ID, or <see langword="null"/>.</param>
        /// <returns>The active monitors; empty if the configuration cannot be read.</returns>
        public static List<MonitorInfo> GetActiveMonitors(Guid? controlContainerId)
        {
            var result = new List<MonitorInfo>();
            if (!TryQuery(out NativeMethods.DisplayConfigPathInfo[] paths, out NativeMethods.DisplayConfigModeInfo[] modes))
            {
                return result;
            }

            // Map monitor interface paths to device nodes, for the container ID comparison.
            var monitorNodes = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            foreach (DeviceInterfaceEntry entry in DeviceInterfaces.List(NativeMethods.MonitorInterfaceGuid))
            {
                monitorNodes[entry.Path] = entry.DevInst;
            }

            foreach (NativeMethods.DisplayConfigPathInfo path in paths)
            {
                var target = new NativeMethods.DisplayConfigTargetDeviceName
                {
                    Header = new NativeMethods.DisplayConfigDeviceInfoHeader
                    {
                        Type = NativeMethods.DisplayConfigGetTargetName,
                        Size = (uint)Marshal.SizeOf<NativeMethods.DisplayConfigTargetDeviceName>(),
                        AdapterId = path.TargetInfo.AdapterId,
                        Id = path.TargetInfo.Id,
                    },
                };
                if (NativeMethods.DisplayConfigGetDeviceInfo(ref target) != 0)
                {
                    continue;
                }

                var source = new NativeMethods.DisplayConfigSourceDeviceName
                {
                    Header = new NativeMethods.DisplayConfigDeviceInfoHeader
                    {
                        Type = NativeMethods.DisplayConfigGetSourceName,
                        Size = (uint)Marshal.SizeOf<NativeMethods.DisplayConfigSourceDeviceName>(),
                        AdapterId = path.SourceInfo.AdapterId,
                        Id = path.SourceInfo.Id,
                    },
                };
                string gdiName = NativeMethods.DisplayConfigGetDeviceInfo(ref source) == 0 ? source.ViewGdiDeviceName : string.Empty;

                int width = 0;
                int height = 0;
                uint modeIndex = path.SourceInfo.ModeInfoIndex;
                if (modeIndex < modes.Length && modes[modeIndex].InfoType == NativeMethods.DisplayConfigModeInfoTypeSource)
                {
                    width = (int)modes[modeIndex].SourceWidth;
                    height = (int)modes[modeIndex].SourceHeight;
                }

                bool sameContainer = controlContainerId.HasValue
                    && target.MonitorDevicePath is not null
                    && monitorNodes.TryGetValue(target.MonitorDevicePath, out uint node)
                    && DeviceInterfaces.GetContainerId(node) == controlContainerId;

                bool edidValid = (target.Flags & NativeMethods.TargetNameFlagEdidIdsValid) != 0;
                result.Add(new MonitorInfo(
                    gdiName,
                    target.MonitorFriendlyDeviceName ?? string.Empty,
                    edidValid,
                    edidValid ? DecodeManufacturer(target.EdidManufactureId) : string.Empty,
                    edidValid ? target.EdidProductCodeId : (ushort)0,
                    width,
                    height,
                    sameContainer,
                    target.MonitorDevicePath,
                    ToRotation(path.TargetInfo.Rotation)));
            }

            return result;
        }

        /// <summary>Converts a DISPLAYCONFIG_ROTATION value.</summary>
        /// <param name="value">The value from the display configuration.</param>
        /// <returns>The rotation, or <see cref="DisplayRotation.Unknown"/> for any other value.</returns>
        public static DisplayRotation ToRotation(uint value)
        {
            return value switch
            {
                RotationIdentity => DisplayRotation.NotRotated,
                Rotation90 => DisplayRotation.Rotate90,
                Rotation180 => DisplayRotation.Rotate180,
                Rotation270 => DisplayRotation.Rotate270,
                _ => DisplayRotation.Unknown,
            };
        }

        /// <summary>Decodes the three-letter EDID manufacturer code.</summary>
        /// <param name="rawId">The raw manufacturer ID.</param>
        /// <returns>Three letters A–Z, or an empty string if invalid.</returns>
        public static string DecodeManufacturer(ushort rawId)
        {
            int value = ((rawId & 0xFF) << 8) | (rawId >> 8);
            var letters = new char[3];
            for (int i = 0; i < 3; i++)
            {
                int code = (value >> (10 - (5 * i))) & 0x1F;
                if (code < 1 || code > 26)
                {
                    return string.Empty;
                }

                letters[i] = (char)('A' + code - 1);
            }

            return new string(letters);
        }

        private static bool TryQuery(out NativeMethods.DisplayConfigPathInfo[] paths, out NativeMethods.DisplayConfigModeInfo[] modes)
        {
            for (int attempt = 0; attempt < MaxQueryAttempts; attempt++)
            {
                if (NativeMethods.GetDisplayConfigBufferSizes(NativeMethods.QdcOnlyActivePaths, out uint pathCount, out uint modeCount) != 0)
                {
                    break;
                }

                paths = new NativeMethods.DisplayConfigPathInfo[pathCount];
                modes = new NativeMethods.DisplayConfigModeInfo[modeCount];
                int status = NativeMethods.QueryDisplayConfig(NativeMethods.QdcOnlyActivePaths, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
                if (status == 0)
                {
                    Array.Resize(ref paths, (int)pathCount);
                    Array.Resize(ref modes, (int)modeCount);
                    return true;
                }

                if (status != NativeMethods.ErrorInsufficientBuffer)
                {
                    break;
                }
            }

            paths = Array.Empty<NativeMethods.DisplayConfigPathInfo>();
            modes = Array.Empty<NativeMethods.DisplayConfigModeInfo>();
            return false;
        }
    }
}
