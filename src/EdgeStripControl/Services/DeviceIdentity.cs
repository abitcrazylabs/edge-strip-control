using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>
    /// Turns a unit's serial number into a device ID that cannot be reversed: HMAC-SHA256 keyed with a random
    /// per-installation key.
    /// </summary>
    internal static class DeviceIdentity
    {
        /// <summary>
        /// Computes the device ID.
        /// </summary>
        /// <param name="key">The 32-byte device key from the settings.</param>
        /// <param name="identitySource">The serial-number-based identity text (memory only).</param>
        /// <returns>The ID as 64 lowercase hexadecimal characters.</returns>
        public static string ComputeId(byte[] key, string identitySource)
        {
            if (key is null || key.Length != AppSettings.DeviceKeyLength)
            {
                throw new ArgumentException("The device key must be 32 bytes.", nameof(key));
            }

            if (identitySource is null)
            {
                throw new ArgumentNullException(nameof(identitySource));
            }

            using (var hmac = new HMACSHA256(key))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(identitySource));
                var text = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return text.ToString();
            }
        }

        /// <summary>
        /// Creates a new random device key.
        /// </summary>
        /// <returns>32 random bytes from the system's cryptographic random number generator.</returns>
        public static byte[] CreateKey()
        {
            var key = new byte[AppSettings.DeviceKeyLength];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(key);
            }

            return key;
        }

        /// <summary>
        /// Returns the first 8 characters of a device ID, for the diagnostics view.
        /// </summary>
        /// <param name="id">The device ID.</param>
        /// <returns>The shortened ID.</returns>
        public static string ShortId(string id)
        {
            return id is not null && id.Length > 8 ? id.Substring(0, 8) : id ?? string.Empty;
        }
    }
}
