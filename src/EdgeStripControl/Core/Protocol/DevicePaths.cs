using System;
using System.Globalization;
using System.Text;

namespace EdgeStripControl.Core.Protocol
{
    /// <summary>Pure helpers for Windows device interface paths.</summary>
    internal static class DevicePaths
    {
        /// <summary>Returns whether a device path names a supported control channel VID/PID.</summary>
        /// <param name="devicePath">The device interface path.</param>
        /// <returns><see langword="true"/> if the path contains a supported VID/PID pair.</returns>
        public static bool HasSupportedVidPid(string? devicePath)
        {
            if (string.IsNullOrEmpty(devicePath))
            {
                return false;
            }

            foreach (ushort productId in EdgeProtocol.SupportedProductIds)
            {
                string token = string.Format(CultureInfo.InvariantCulture, "vid_{0:x4}&pid_{1:x4}", EdgeProtocol.VendorId, productId);
                if (devicePath!.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns a display-safe form of a device path: every '#'-separated segment after the second one,
        /// except a final interface class GUID, is replaced by "***".
        /// </summary>
        /// <param name="devicePath">The device interface path.</param>
        /// <returns>The masked path.</returns>
        public static string Mask(string? devicePath)
        {
            if (string.IsNullOrEmpty(devicePath))
            {
                return string.Empty;
            }

            string[] parts = devicePath!.Split('#');
            var result = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    result.Append('#');
                }

                bool isLastGuid = i == parts.Length - 1 && parts[i].StartsWith("{", StringComparison.Ordinal);
                result.Append(i < 2 || isLastGuid ? parts[i] : "***");
            }

            return result.ToString();
        }

        /// <summary>Formats bytes as upper-case hex pairs separated by spaces.</summary>
        /// <param name="data">The bytes to format.</param>
        /// <returns>For example "01 0E 00 00 00 06 32 32 32 (+55 x 00)".</returns>
        public static string ToHex(byte[]? data)
        {
            if (data is null || data.Length == 0)
            {
                return string.Empty;
            }

            int last = data.Length - 1;
            while (last > 1 && data[last] == 0)
            {
                last--;
            }

            var text = new StringBuilder();
            for (int i = 0; i <= last; i++)
            {
                if (i > 0)
                {
                    text.Append(' ');
                }

                text.Append(data[i].ToString("X2", CultureInfo.InvariantCulture));
            }

            int zeros = data.Length - 1 - last;
            if (zeros > 0)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, " (+{0} x 00)", zeros));
            }

            return text.ToString();
        }
    }
}
