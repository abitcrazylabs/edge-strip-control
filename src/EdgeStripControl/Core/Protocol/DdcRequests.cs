using System.Collections.Generic;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>
    /// Result of checking a DDC/CI request against the allow-list and deny-list.
    /// </summary>
    internal enum DdcCheckResult
    {
        /// <summary>The request may be sent.</summary>
        Allowed = 0,

        /// <summary>The VCP code is not on the allow-list.</summary>
        NotAllowed = 1,

        /// <summary>The VCP code may be written, but not with this value.</summary>
        ValueNotAllowed = 2,

        /// <summary>The VCP code is on the deny-list and is never written.</summary>
        DeniedPermanently = 3,
    }

    /// <summary>Safety checks and value mapping for DDC/CI.</summary>
    internal static class DdcRequests
    {
        /// <summary>Checks a VCP write.</summary>
        /// <param name="vcpCode">The VCP code.</param>
        /// <param name="value">The value to write.</param>
        /// <returns>The check result.</returns>
        public static DdcCheckResult CheckWrite(byte vcpCode, uint value)
        {
            if (Contains(EdgeProtocol.DeniedVcpCodes, vcpCode))
            {
                return DdcCheckResult.DeniedPermanently;
            }

            if (vcpCode != EdgeProtocol.VcpPowerMode)
            {
                return DdcCheckResult.NotAllowed;
            }

            return value <= byte.MaxValue && Contains(EdgeProtocol.AllowedPowerValues, (byte)value)
                ? DdcCheckResult.Allowed
                : DdcCheckResult.ValueNotAllowed;
        }

        /// <summary>Checks a VCP read.</summary>
        /// <param name="vcpCode">The VCP code.</param>
        /// <returns>The check result.</returns>
        public static DdcCheckResult CheckRead(byte vcpCode)
        {
            return Contains(EdgeProtocol.AllowedVcpReads, vcpCode) ? DdcCheckResult.Allowed : DdcCheckResult.NotAllowed;
        }

        /// <summary>
        /// Converts a VCP 0xD6 reading to a power state (MCCS: 0x01 on; 0x02 standby, 0x03 suspend, 0x04 soft off,
        /// 0x05 hard off).
        /// </summary>
        /// <param name="value">The value read from VCP 0xD6.</param>
        /// <returns><see cref="PowerState.On"/>, <see cref="PowerState.Off"/>, or <see cref="PowerState.Unknown"/>.</returns>
        public static PowerState ToPowerState(uint value)
        {
            if (value == EdgeProtocol.PowerOn)
            {
                return PowerState.On;
            }

            return value >= 0x02 && value <= EdgeProtocol.PowerHardOff ? PowerState.Off : PowerState.Unknown;
        }

        private static bool Contains(IReadOnlyList<byte> list, byte value)
        {
            foreach (byte item in list)
            {
                if (item == value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
