using System.Collections.Generic;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// Outcome of one DDC/CI call.
    /// </summary>
    internal enum DdcStatus
    {
        /// <summary>The call succeeded.</summary>
        Ok = 0,

        /// <summary>The monitor is not among the active displays, or it is shown as part of a duplicated (cloned) display.</summary>
        MonitorNotFound = 1,

        /// <summary>The monitor did not answer (DDC/CI turned off, cable not connected, or a bus error).</summary>
        NoResponse = 2,

        /// <summary>The request failed the allow-list or deny-list check and was not sent.</summary>
        Rejected = 3,
    }

    /// <summary>
    /// Result of reading one VCP code.
    /// </summary>
    internal sealed class DdcReading
    {
        private DdcReading(DdcStatus status, uint value)
        {
            Status = status;
            Value = value;
        }

        /// <summary>Gets the outcome.</summary>
        public DdcStatus Status { get; }

        /// <summary>Gets the current value when <see cref="Status"/> is <see cref="DdcStatus.Ok"/>.</summary>
        public uint Value { get; }

        /// <summary>
        /// Creates a successful reading.
        /// </summary>
        /// <param name="value">The current value.</param>
        /// <returns>The reading.</returns>
        public static DdcReading Success(uint value)
        {
            return new DdcReading(DdcStatus.Ok, value);
        }

        /// <summary>
        /// Creates a failed reading.
        /// </summary>
        /// <param name="status">The failure status.</param>
        /// <returns>The reading.</returns>
        public static DdcReading Failure(DdcStatus status)
        {
            return new DdcReading(status, 0);
        }
    }

    /// <summary>Screen power through DDC/CI.</summary>
    internal interface IPowerController
    {
        /// <summary>Lists the active monitors with their EDID model IDs and GDI names.</summary>
        /// <returns>The active monitors; empty if the display configuration cannot be read.</returns>
        IReadOnlyList<MonitorInfo> GetActiveMonitors();

        /// <summary>Reads one VCP code.</summary>
        /// <param name="gdiName">The monitor's GDI device name, for example \\.\DISPLAY2.</param>
        /// <param name="vcpCode">The VCP code.</param>
        /// <returns>The reading.</returns>
        DdcReading Read(string gdiName, byte vcpCode);

        /// <summary>Writes one VCP code.</summary>
        /// <param name="gdiName">The monitor's GDI device name, for example \\.\DISPLAY2.</param>
        /// <param name="vcpCode">The VCP code.</param>
        /// <param name="value">The value.</param>
        /// <returns>The outcome.</returns>
        DdcStatus Write(string gdiName, byte vcpCode, byte value);
    }
}
