using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Core.Pairing
{
    /// <summary>
    /// The active monitors that may be the XENEON EDGE, and how they were found.
    /// </summary>
    internal sealed class MonitorCandidates
    {
        /// <summary>Initializes a new instance of the <see cref="MonitorCandidates"/> class.</summary>
        /// <param name="method">How the candidates were found.</param>
        /// <param name="indices">Indices of the candidates in the monitor list.</param>
        public MonitorCandidates(PairingMethod method, IReadOnlyList<int> indices)
        {
            Method = method;
            Indices = indices ?? throw new ArgumentNullException(nameof(indices));
        }

        /// <summary>Gets a result with no candidates.</summary>
        public static MonitorCandidates None { get; } = new MonitorCandidates(PairingMethod.None, Array.AsReadOnly(Array.Empty<int>()));

        /// <summary>Gets how the candidates were found.</summary>
        public PairingMethod Method { get; }

        /// <summary>Gets the indices of the candidates in the monitor list (one when unique).</summary>
        public IReadOnlyList<int> Indices { get; }

        /// <summary>Gets the index of the only candidate, or -1 when there is none or more than one.</summary>
        public int UniqueIndex => Indices.Count == 1 ? Indices[0] : -1;
    }

    /// <summary>
    /// The VCP 0x10 (luminance) and 0x12 (contrast) readings of one candidate monitor.
    /// </summary>
    internal sealed class MonitorLevels
    {
        /// <summary>Initializes a new instance of the <see cref="MonitorLevels"/> class.</summary>
        /// <param name="luminance">The VCP 0x10 reading.</param>
        /// <param name="contrast">The VCP 0x12 reading.</param>
        public MonitorLevels(uint luminance, uint contrast)
        {
            Luminance = luminance;
            Contrast = contrast;
        }

        /// <summary>Gets the VCP 0x10 reading.</summary>
        public uint Luminance { get; }

        /// <summary>Gets the VCP 0x12 reading.</summary>
        public uint Contrast { get; }
    }

    /// <summary>Finds the XENEON EDGE among the active monitors.</summary>
    internal static class MonitorPairing
    {
        /// <summary>
        /// Finds the monitors that may be the XENEON EDGE, in this order: 1. exactly one monitor with the control
        /// channel's container ID; 2. the monitors with the XENEON EDGE EDID model IDs (one or more); 3. when no
        /// monitor has those IDs: the only monitor without valid EDID IDs that has the native resolution.
        /// </summary>
        /// <param name="monitors">The active monitors.</param>
        /// <returns>The candidates; <see cref="MonitorCandidates.None"/> when nothing matches.</returns>
        public static MonitorCandidates FindCandidates(IReadOnlyList<MonitorInfo> monitors)
        {
            if (monitors is null)
            {
                throw new ArgumentNullException(nameof(monitors));
            }

            var container = new List<int>();
            var edid = new List<int>();
            var resolution = new List<int>();
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo monitor = monitors[i];
                if (monitor.SameContainer)
                {
                    container.Add(i);
                }

                if (IsEdgeModel(monitor))
                {
                    edid.Add(i);
                }
                else if (!monitor.EdidIdsValid && HasNativeResolution(monitor))
                {
                    resolution.Add(i);
                }
            }

            if (container.Count == 1)
            {
                return new MonitorCandidates(PairingMethod.ContainerId, container.AsReadOnly());
            }

            if (edid.Count > 0)
            {
                return new MonitorCandidates(PairingMethod.EdidModel, edid.AsReadOnly());
            }

            if (resolution.Count == 1)
            {
                return new MonitorCandidates(PairingMethod.NativeResolution, resolution.AsReadOnly());
            }

            return MonitorCandidates.None;
        }

        /// <summary>
        /// Chooses the candidate whose VCP 0x10/0x12 readings equal the unit's backlight and contrast.
        /// </summary>
        /// <param name="backlight">The unit's backlight read through HID.</param>
        /// <param name="contrast">The unit's contrast read through HID.</param>
        /// <param name="readings">The readings of each candidate, in candidate order; <see langword="null"/> when a candidate did not answer.</param>
        /// <returns>The position of the only matching reading, or -1.</returns>
        public static int MatchByLevels(byte backlight, byte contrast, IReadOnlyList<MonitorLevels?> readings)
        {
            if (readings is null)
            {
                throw new ArgumentNullException(nameof(readings));
            }

            int match = -1;
            for (int i = 0; i < readings.Count; i++)
            {
                MonitorLevels? levels = readings[i];
                if (levels is not null && levels.Luminance == backlight && levels.Contrast == contrast)
                {
                    if (match >= 0)
                    {
                        return -1;
                    }

                    match = i;
                }
            }

            return match;
        }

        /// <summary>Returns whether a monitor reports the XENEON EDGE EDID model IDs.</summary>
        /// <param name="monitor">The monitor.</param>
        /// <returns><see langword="true"/> for a XENEON EDGE monitor.</returns>
        public static bool IsEdgeModel(MonitorInfo monitor)
        {
            return monitor is not null
                && monitor.EdidIdsValid
                && monitor.EdidProductCode == EdgeProtocol.EdidProductCode
                && string.Equals(monitor.EdidManufacturer, EdgeProtocol.EdidManufacturer, StringComparison.Ordinal);
        }

        private static bool HasNativeResolution(MonitorInfo monitor)
        {
            return (monitor.Width == EdgeProtocol.NativeLongSide && monitor.Height == EdgeProtocol.NativeShortSide)
                || (monitor.Width == EdgeProtocol.NativeShortSide && monitor.Height == EdgeProtocol.NativeLongSide);
        }
    }
}
