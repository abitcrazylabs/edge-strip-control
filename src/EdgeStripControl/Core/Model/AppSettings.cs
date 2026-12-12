using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Model
{
    /// <summary>Immutable application settings.</summary>
    internal sealed class AppSettings
    {
        /// <summary>Current settings file format version.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>
        /// Default automatic apply delay, in milliseconds.
        /// </summary>
        public const int DefaultApplyDelayMs = 1000;

        /// <summary>
        /// Length of the device key, in bytes.
        /// </summary>
        public const int DeviceKeyLength = 32;

        /// <summary>Most user presets that are kept.</summary>
        public const int MaxUserPresets = 20;

        private readonly byte[] _deviceKey;

        /// <summary>Initializes a new instance of the <see cref="AppSettings"/> class.</summary>
        /// <param name="applyMode">When display changes are written to the device.</param>
        /// <param name="applyDelayMs">Automatic apply delay, in milliseconds (one of <see cref="AllowedApplyDelaysMs"/>).</param>
        /// <param name="theme">The appearance choice.</param>
        /// <param name="gestures">The swipe gesture settings; <see langword="null"/> means the defaults.</param>
        /// <param name="deviceKey">The key for device ID hashes (32 bytes), or an empty array if none exists yet.</param>
        /// <param name="devices">The remembered devices.</param>
        /// <param name="presets">The user presets (at most <see cref="MaxUserPresets"/> are kept).</param>
        /// <param name="firstCloseNoticeShown">Whether the "still running in the notification area" notice was shown.</param>
        /// <param name="language">The interface language (one of <see cref="SupportedLanguages"/>), or <see langword="null"/> if none was chosen yet.</param>
        /// <param name="textSize">The text size of the windows.</param>
        public AppSettings(
            ApplyMode applyMode,
            int applyDelayMs,
            ThemeMode theme,
            GestureSettings? gestures,
            byte[] deviceKey,
            IEnumerable<DeviceRecord> devices,
            IEnumerable<Preset> presets,
            bool firstCloseNoticeShown,
            string? language,
            TextSize textSize)
        {
            ApplyMode = IsValidApplyMode(applyMode) ? applyMode : ApplyMode.Manual;
            ApplyDelayMs = IsValidApplyDelay(applyDelayMs) ? applyDelayMs : DefaultApplyDelayMs;
            Theme = IsValidTheme(theme) ? theme : ThemeMode.System;
            Gestures = gestures ?? GestureSettings.Default;
            _deviceKey = deviceKey is not null && deviceKey.Length == DeviceKeyLength ? (byte[])deviceKey.Clone() : new byte[0];
            Devices = Validate(devices).AsReadOnly();
            Presets = ValidatePresets(presets).AsReadOnly();
            FirstCloseNoticeShown = firstCloseNoticeShown;
            Language = IsValidLanguage(language) ? language : null;
            TextSize = IsValidTextSize(textSize) ? textSize : TextSize.Medium;
        }

        /// <summary>Gets the allowed automatic apply delays, in milliseconds.</summary>
        public static IReadOnlyList<int> AllowedApplyDelaysMs { get; } = Array.AsReadOnly(new[] { 1000, 2000, 3000 });

        /// <summary>Gets the codes of the interface languages, in menu order.</summary>
        public static IReadOnlyList<string> SupportedLanguages { get; } = Array.AsReadOnly(new[] { "en", "zh-Hant", "zh-Hans", "ja", "ko" });

        /// <summary>
        /// Gets the default settings: manual apply (nothing is written until Apply is pressed), the
        /// default gesture, no user presets, no device key yet (it is created on first start), no
        /// language yet (it is chosen from the Windows display language on first start), and medium text.
        /// </summary>
        public static AppSettings Default { get; } = new AppSettings(
            ApplyMode.Manual,
            DefaultApplyDelayMs,
            ThemeMode.System,
            GestureSettings.Default,
            new byte[0],
            new DeviceRecord[0],
            new Preset[0],
            false,
            null,
            TextSize.Medium);

        /// <summary>
        /// Gets when display changes are written to the device.
        /// </summary>
        public ApplyMode ApplyMode { get; }

        /// <summary>
        /// Gets the automatic apply delay, in milliseconds.
        /// </summary>
        public int ApplyDelayMs { get; }

        /// <summary>
        /// Gets the appearance choice.
        /// </summary>
        public ThemeMode Theme { get; }

        /// <summary>
        /// Gets the swipe gesture settings.
        /// </summary>
        public GestureSettings Gestures { get; }

        /// <summary>
        /// Gets a value indicating whether a valid device key exists.
        /// </summary>
        public bool HasDeviceKey => _deviceKey.Length == DeviceKeyLength;

        /// <summary>
        /// Gets the remembered devices.
        /// </summary>
        public IReadOnlyList<DeviceRecord> Devices { get; }

        /// <summary>
        /// Gets the user presets, in the order they were saved.
        /// </summary>
        public IReadOnlyList<Preset> Presets { get; }

        /// <summary>
        /// Gets a value indicating whether the notice "still running in the notification area" was
        /// already shown (it is shown once, the first time the main window is closed).
        /// </summary>
        public bool FirstCloseNoticeShown { get; }

        /// <summary>
        /// Gets the interface language (one of <see cref="SupportedLanguages"/>), or <see langword="null"/> if none
        /// was chosen yet.
        /// </summary>
        public string? Language { get; }

        /// <summary>
        /// Gets the text size of the windows.
        /// </summary>
        public TextSize TextSize { get; }

        /// <summary>
        /// Returns whether <paramref name="value"/> is a defined <see cref="Model.TextSize"/> value.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <returns><see langword="true"/> if the value is defined; otherwise <see langword="false"/>.</returns>
        public static bool IsValidTextSize(TextSize value)
        {
            return value == TextSize.Small || value == TextSize.Medium || value == TextSize.Large;
        }

        /// <summary>
        /// Returns whether <paramref name="value"/> is one of <see cref="SupportedLanguages"/> (exact match).
        /// </summary>
        /// <param name="value">The language code.</param>
        /// <returns><see langword="true"/> if the language is supported; otherwise <see langword="false"/>.</returns>
        public static bool IsValidLanguage(string? value)
        {
            foreach (string language in SupportedLanguages)
            {
                if (string.Equals(language, value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether <paramref name="value"/> is a defined <see cref="Model.ApplyMode"/> value.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <returns><see langword="true"/> if the value is defined; otherwise <see langword="false"/>.</returns>
        public static bool IsValidApplyMode(ApplyMode value)
        {
            return value == ApplyMode.Auto || value == ApplyMode.Manual;
        }

        /// <summary>Returns whether <paramref name="value"/> is one of the allowed apply delays.</summary>
        /// <param name="value">The delay in milliseconds.</param>
        /// <returns><see langword="true"/> if the value is allowed; otherwise <see langword="false"/>.</returns>
        public static bool IsValidApplyDelay(int value)
        {
            foreach (int allowed in AllowedApplyDelaysMs)
            {
                if (allowed == value)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns whether <paramref name="value"/> is a defined <see cref="ThemeMode"/> value.</summary>
        /// <param name="value">The value to check.</param>
        /// <returns><see langword="true"/> if the value is defined; otherwise <see langword="false"/>.</returns>
        public static bool IsValidTheme(ThemeMode value)
        {
            return value == ThemeMode.System || value == ThemeMode.Light || value == ThemeMode.Dark;
        }

        /// <summary>
        /// Returns a copy of the device key.
        /// </summary>
        /// <returns>The 32-byte key, or an empty array if none exists.</returns>
        public byte[] GetDeviceKey()
        {
            return (byte[])_deviceKey.Clone();
        }

        /// <summary>
        /// Returns the record of a device, or <see langword="null"/> if the device is not remembered.
        /// </summary>
        /// <param name="id">The device ID.</param>
        /// <returns>The record, or <see langword="null"/>.</returns>
        public DeviceRecord? FindDevice(string id)
        {
            foreach (DeviceRecord device in Devices)
            {
                if (string.Equals(device.Id, id, StringComparison.Ordinal))
                {
                    return device;
                }
            }

            return null;
        }

        /// <summary>Returns the user preset with an ID, or <see langword="null"/>.</summary>
        /// <param name="id">The preset ID.</param>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public Preset? FindPreset(string? id)
        {
            foreach (Preset preset in Presets)
            {
                if (string.Equals(preset.Id, id, StringComparison.Ordinal))
                {
                    return preset;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns a copy with a new apply mode.
        /// </summary>
        /// <param name="value">The apply mode.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithApplyMode(ApplyMode value)
        {
            return new AppSettings(value, ApplyDelayMs, Theme, Gestures, _deviceKey, Devices, Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>Returns a copy with a new apply delay.</summary>
        /// <param name="value">The delay in milliseconds (one of <see cref="AllowedApplyDelaysMs"/>).</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithApplyDelay(int value)
        {
            return new AppSettings(ApplyMode, value, Theme, Gestures, _deviceKey, Devices, Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy with a new appearance choice.
        /// </summary>
        /// <param name="value">The appearance choice.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithTheme(ThemeMode value)
        {
            return new AppSettings(ApplyMode, ApplyDelayMs, value, Gestures, _deviceKey, Devices, Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy with new gesture settings.
        /// </summary>
        /// <param name="value">The gesture settings.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithGestures(GestureSettings value)
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, value, _deviceKey, Devices, Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy with a new list of user presets.
        /// </summary>
        /// <param name="value">The user presets.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithPresets(IEnumerable<Preset> value)
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, _deviceKey, Devices, value, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy that remembers whether the first-close notice was shown.
        /// </summary>
        /// <param name="value">Whether it was shown.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithFirstCloseNoticeShown(bool value)
        {
            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, _deviceKey, Devices, Presets, value, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy with a new text size.
        /// </summary>
        /// <param name="value">The text size.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithTextSize(TextSize value)
        {
            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, _deviceKey, Devices, Presets, FirstCloseNoticeShown, Language, value);
        }

        /// <summary>Returns a copy with a new interface language.</summary>
        /// <param name="value">The language code (one of <see cref="SupportedLanguages"/>).</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithLanguage(string value)
        {
            if (!IsValidLanguage(value))
            {
                throw new ArgumentException("The language is not supported.", nameof(value));
            }

            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, _deviceKey, Devices, Presets, FirstCloseNoticeShown, value, TextSize);
        }

        /// <summary>Returns a copy with a new device key.</summary>
        /// <param name="key">The new 32-byte key.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithNewDeviceKey(byte[] key)
        {
            if (key is null || key.Length != DeviceKeyLength)
            {
                throw new ArgumentException("The device key must be 32 bytes.", nameof(key));
            }

            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, key, new DeviceRecord[0], Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        /// <summary>
        /// Returns a copy in which the record with the same ID is replaced, or the record is added.
        /// </summary>
        /// <param name="record">The device record.</param>
        /// <returns>The new settings.</returns>
        public AppSettings WithDevice(DeviceRecord record)
        {
            if (record is null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            var devices = new List<DeviceRecord>();
            bool replaced = false;
            foreach (DeviceRecord device in Devices)
            {
                if (string.Equals(device.Id, record.Id, StringComparison.Ordinal))
                {
                    devices.Add(record);
                    replaced = true;
                }
                else
                {
                    devices.Add(device);
                }
            }

            if (!replaced)
            {
                devices.Add(record);
            }

            return new AppSettings(ApplyMode, ApplyDelayMs, Theme, Gestures, _deviceKey, devices, Presets, FirstCloseNoticeShown, Language, TextSize);
        }

        private static List<DeviceRecord> Validate(IEnumerable<DeviceRecord>? devices)
        {
            var result = new List<DeviceRecord>();
            if (devices is null)
            {
                return result;
            }

            // Duplicate IDs or numbers: the first record wins.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var numbers = new HashSet<int>();
            foreach (DeviceRecord device in devices)
            {
                if (device is not null && ids.Add(device.Id) && numbers.Add(device.Number))
                {
                    result.Add(device);
                }
            }

            return result;
        }

        private static List<Preset> ValidatePresets(IEnumerable<Preset>? presets)
        {
            var result = new List<Preset>();
            if (presets is null)
            {
                return result;
            }

            // Only user presets are stored. Duplicate IDs or names: the first one wins.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Preset preset in presets)
            {
                if (result.Count >= MaxUserPresets)
                {
                    break;
                }

                if (preset is not null
                    && preset.Kind == PresetKind.User
                    && ids.Add(preset.Id)
                    && names.Add(preset.Name ?? string.Empty))
                {
                    result.Add(preset);
                }
            }

            return result;
        }
    }
}
