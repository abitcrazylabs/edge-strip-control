using System;

namespace EdgeStripControl.Core.Model
{
    /// <summary>What is remembered about one XENEON EDGE.</summary>
    internal sealed class DeviceRecord
    {
        /// <summary>Length of a device ID: 32 bytes as lowercase hexadecimal.</summary>
        public const int IdLength = 64;

        /// <summary>Highest device number that is assigned.</summary>
        public const int MaxNumber = 99;

        /// <summary>Initializes a new instance of the <see cref="DeviceRecord"/> class.</summary>
        /// <param name="id">The device ID (64 lowercase hexadecimal characters).</param>
        /// <param name="number">The device number shown as #1, #2… (1–99).</param>
        /// <param name="lastApplied">The values last confirmed on the device, if any.</param>
        /// <param name="selectedPresetId">The preset last chosen for this device, if any; an ID that is not well-formed is dropped.</param>
        /// <exception cref="ArgumentException">The ID or number is not valid.</exception>
        public DeviceRecord(string id, int number, DisplaySettings? lastApplied, string? selectedPresetId = null)
        {
            if (!IsValidId(id))
            {
                throw new ArgumentException("The device ID is not valid.", nameof(id));
            }

            if (!IsValidNumber(number))
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "The device number must be 1-99.");
            }

            Id = id;
            Number = number;
            LastApplied = lastApplied;
            SelectedPresetId = IsValidPresetId(selectedPresetId) ? selectedPresetId : null;
        }

        /// <summary>Gets the device ID (hash of the serial number; never the serial number itself).</summary>
        public string Id { get; }

        /// <summary>Gets the device number shown as #1, #2….</summary>
        public int Number { get; }

        /// <summary>Gets the values last confirmed on the device, or <see langword="null"/>.</summary>
        public DisplaySettings? LastApplied { get; }

        /// <summary>Gets the ID of the preset last chosen for this device, or <see langword="null"/>.</summary>
        public string? SelectedPresetId { get; }

        /// <summary>Returns whether <paramref name="id"/> is a well-formed device ID.</summary>
        /// <param name="id">The text to check.</param>
        /// <returns><see langword="true"/> if it is 64 lowercase hexadecimal characters.</returns>
        public static bool IsValidId(string? id)
        {
            if (id is null || id.Length != IdLength)
            {
                return false;
            }

            foreach (char c in id)
            {
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!hex)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns whether <paramref name="number"/> is a legal device number.</summary>
        /// <param name="number">The number to check.</param>
        /// <returns><see langword="true"/> if it is 1–99.</returns>
        public static bool IsValidNumber(int number)
        {
            return number >= 1 && number <= MaxNumber;
        }

        /// <summary>
        /// Returns whether <paramref name="id"/> can be stored as the selected preset: a built-in ID, "My initial
        /// values", or a well-formed user preset ID.
        /// </summary>
        /// <param name="id">The text to check.</param>
        /// <returns><see langword="true"/> if it is well-formed.</returns>
        public static bool IsValidPresetId(string? id)
        {
            return BuiltInPresets.Find(id) is not null
                || string.Equals(id, Preset.InitialId, StringComparison.Ordinal)
                || Preset.IsUserId(id);
        }

        /// <summary>
        /// Returns a copy with new last-applied values.
        /// </summary>
        /// <param name="values">The values confirmed on the device.</param>
        /// <returns>The new record.</returns>
        public DeviceRecord WithLastApplied(DisplaySettings? values)
        {
            return new DeviceRecord(Id, Number, values, SelectedPresetId);
        }

        /// <summary>Returns a copy with another selected preset.</summary>
        /// <param name="presetId">The preset ID, or <see langword="null"/> for none.</param>
        /// <returns>The new record.</returns>
        public DeviceRecord WithSelectedPreset(string? presetId)
        {
            return new DeviceRecord(Id, Number, LastApplied, presetId);
        }
    }
}
