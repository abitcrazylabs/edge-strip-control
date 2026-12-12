using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Storage
{
    /// <summary>
    /// Stores the settings as JSON in %APPDATA%\EdgeStripControl\settings.json using the built-in
    /// <see cref="DataContractJsonSerializer"/>.
    /// </summary>
    internal sealed class JsonSettingsStore : ISettingsStore
    {
        private const string FolderName = "EdgeStripControl";
        private const string FileName = "settings.json";
        private const string TempFileName = "settings.json.tmp";
        private const string BadFileName = "settings.bad.json";
        private const string TextSizeSmall = "small";
        private const string TextSizeMedium = "medium";
        private const string TextSizeLarge = "large";
        private const string ThemeSystem = "system";
        private const string ThemeLight = "light";
        private const string ThemeDark = "dark";
        private const string DirectionDown = "down";
        private const string DirectionUp = "up";
        private const string DirectionLeft = "left";
        private const string DirectionRight = "right";

        /// <summary>
        /// Files larger than this are treated as corrupt (a valid file is far smaller).
        /// </summary>
        private const long MaxFileBytes = 64 * 1024;

        private readonly string _directory;
        private readonly string _path;
        private readonly string _tempPath;
        private readonly string _badPath;

        /// <summary>
        /// Set when the file was written by a newer version; such a file is never overwritten.
        /// </summary>
        private bool _readOnly;

        /// <summary>Initializes a new instance of the <see cref="JsonSettingsStore"/> class.</summary>
        /// <param name="directory">The folder that holds the settings file.</param>
        public JsonSettingsStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("A settings folder is required.", nameof(directory));
            }

            _directory = directory;
            _path = Path.Combine(directory, FileName);
            _tempPath = Path.Combine(directory, TempFileName);
            _badPath = Path.Combine(directory, BadFileName);
        }

        /// <summary>
        /// Gets the default settings folder: %APPDATA%\EdgeStripControl (current user only).
        /// </summary>
        /// <returns>The full folder path.</returns>
        public static string GetDefaultDirectory()
        {
            string appData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return Path.Combine(appData, FolderName);
        }

        /// <inheritdoc />
        public SettingsLoadResult LoadOrCreate()
        {
            SettingsFile? file;
            try
            {
                if (!File.Exists(_path))
                {
                    return CreateDefaults(SettingsLoadStatus.CreatedDefaults);
                }

                file = ReadFile();
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                return new SettingsLoadResult(AppSettings.Default, SettingsLoadStatus.Unavailable);
            }

            if (file is null || file.SchemaVersion is null || file.SchemaVersion < 1)
            {
                return RecoverFromCorruptFile();
            }

            if (file.SchemaVersion > AppSettings.CurrentSchemaVersion)
            {
                _readOnly = true;
                return new SettingsLoadResult(AppSettings.Default, SettingsLoadStatus.NewerVersion);
            }

            AppSettings settings = ToSettings(file, out bool corrected);
            if (corrected)
            {
                // Persist the validated values so the file matches what is in use.
                TrySave(settings);
            }

            return new SettingsLoadResult(settings, SettingsLoadStatus.Loaded);
        }

        /// <inheritdoc />
        public bool TrySave(AppSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (_readOnly)
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(_directory);

                // Write the complete content to a temporary file and flush it to disk first,
                // so an interrupted write never leaves a half-written settings.json.
                byte[] content = Serialize(ToFile(settings));
                using (var stream = new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(content, 0, content.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(_path))
                {
                    File.Replace(_tempPath, _path, destinationBackupFileName: null, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(_tempPath, _path);
                }

                return true;
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                TryDelete(_tempPath);
                return false;
            }
        }

        private static AppSettings ToSettings(SettingsFile file, out bool corrected)
        {
            AppSettings defaults = AppSettings.Default;

            // No format upgrades: missing or invalid fields fall back to defaults, the remembered device
            // values are rebuilt from the hardware, and the corrected file is written back.
            corrected = file.SchemaVersion != AppSettings.CurrentSchemaVersion;

            ApplyMode applyMode = defaults.ApplyMode;
            if (string.Equals(file.ApplyMode, nameof(ApplyMode.Auto), StringComparison.Ordinal))
            {
                applyMode = ApplyMode.Auto;
            }
            else if (string.Equals(file.ApplyMode, nameof(ApplyMode.Manual), StringComparison.Ordinal))
            {
                applyMode = ApplyMode.Manual;
            }
            else
            {
                corrected = true;
            }

            int applyDelayMs = defaults.ApplyDelayMs;
            if (file.ApplyDelayMs is int delay && AppSettings.IsValidApplyDelay(delay))
            {
                applyDelayMs = delay;
            }
            else
            {
                corrected = true;
            }

            ThemeMode theme = ParseTheme(file.Theme, ref corrected);

            byte[] key = ParseDeviceKey(file.DeviceKey);
            var devices = new List<DeviceRecord>();
            if (key.Length == AppSettings.DeviceKeyLength)
            {
                foreach (DeviceFile device in file.Devices ?? new List<DeviceFile>())
                {
                    DeviceRecord? record = ToRecord(device);
                    if (record is null)
                    {
                        corrected = true;
                    }
                    else
                    {
                        corrected |= device.SelectedPresetId is not null && record.SelectedPresetId is null;

                        // "My initial values" are no longer stored; drop them from older files.
                        corrected |= device.InitialSnapshot is not null;
                        devices.Add(record);
                    }
                }
            }
            else if (file.DeviceKey is not null || file.Devices is not null)
            {
                // Without a valid key the stored device IDs cannot be matched again.
                corrected = true;
            }

            GestureSettings gestures = ToGestures(file.Gestures, ref corrected);

            var presets = new List<Preset>();
            foreach (PresetFile preset in file.Presets ?? new List<PresetFile>())
            {
                Preset? value = preset is null ? null : Preset.TryCreateUser(preset.Id, preset.Name, ToValues(preset.Values));
                if (value is null)
                {
                    corrected = true;
                }
                else
                {
                    presets.Add(value);
                }
            }

            bool firstCloseNoticeShown = file.FirstCloseNoticeShown ?? false;

            // A missing language is chosen from Windows at startup; an unknown one is dropped the same way.
            string? language = AppSettings.IsValidLanguage(file.Language) ? file.Language : null;
            corrected |= file.Language is not null && language is null;

            TextSize textSize = ParseTextSize(file.TextSize, ref corrected);
            var settings = new AppSettings(applyMode, applyDelayMs, theme, gestures, key, devices, presets, firstCloseNoticeShown, language, textSize);
            corrected |= settings.Devices.Count != devices.Count;
            corrected |= settings.Presets.Count != presets.Count;
            return settings;
        }

        private static TextSize ParseTextSize(string? value, ref bool corrected)
        {
            switch (value)
            {
                case TextSizeSmall:
                    return TextSize.Small;
                case TextSizeMedium:
                    return TextSize.Medium;
                case TextSizeLarge:
                    return TextSize.Large;
                default:
                    corrected = true;
                    return TextSize.Medium;
            }
        }

        private static string TextSizeName(TextSize value)
        {
            return value switch
            {
                TextSize.Small => TextSizeSmall,
                TextSize.Large => TextSizeLarge,
                _ => TextSizeMedium,
            };
        }

        private static ThemeMode ParseTheme(string? value, ref bool corrected)
        {
            switch (value)
            {
                case ThemeSystem:
                    return ThemeMode.System;
                case ThemeLight:
                    return ThemeMode.Light;
                case ThemeDark:
                    return ThemeMode.Dark;
                default:
                    corrected = true;
                    return ThemeMode.System;
            }
        }

        private static GestureSettings ToGestures(GestureFile? file, ref bool corrected)
        {
            GestureSettings defaults = GestureSettings.Default;
            if (file is null)
            {
                corrected = true;
                return defaults;
            }

            bool enabled = defaults.Enabled;
            if (file.Enabled is bool value)
            {
                enabled = value;
            }
            else
            {
                corrected = true;
            }

            int fingers = defaults.Fingers;
            if (file.Fingers is int count && GestureSettings.IsValidFingers(count))
            {
                fingers = count;
            }
            else
            {
                corrected = true;
            }

            SwipeDirection direction;
            switch (file.Direction)
            {
                case DirectionDown:
                    direction = SwipeDirection.Down;
                    break;
                case DirectionUp:
                    direction = SwipeDirection.Up;
                    break;
                case DirectionLeft:
                    direction = SwipeDirection.Left;
                    break;
                case DirectionRight:
                    direction = SwipeDirection.Right;
                    break;
                default:
                    corrected = true;
                    direction = defaults.Direction;
                    break;
            }

            return new GestureSettings(enabled, fingers, direction);
        }

        private static string DirectionName(SwipeDirection direction)
        {
            return direction switch
            {
                SwipeDirection.Up => DirectionUp,
                SwipeDirection.Left => DirectionLeft,
                SwipeDirection.Right => DirectionRight,
                _ => DirectionDown,
            };
        }

        private static string ThemeName(ThemeMode theme)
        {
            return theme switch
            {
                ThemeMode.Light => ThemeLight,
                ThemeMode.Dark => ThemeDark,
                _ => ThemeSystem,
            };
        }

        private static byte[] ParseDeviceKey(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return new byte[0];
            }

            try
            {
                byte[] key = Convert.FromBase64String(value);
                return key.Length == AppSettings.DeviceKeyLength ? key : new byte[0];
            }
            catch (FormatException)
            {
                return new byte[0];
            }
        }

        private static DeviceRecord? ToRecord(DeviceFile? device)
        {
            if (device is null
                || !DeviceRecord.IsValidId(device.Id)
                || device.Number is not int number
                || !DeviceRecord.IsValidNumber(number))
            {
                return null;
            }

            return new DeviceRecord(device.Id!, number, ToValues(device.LastApplied), device.SelectedPresetId);
        }

        private static DisplaySettings? ToValues(DisplayValuesFile? values)
        {
            if (values is null
                || !IsLevel(values.Brightness)
                || !IsLevel(values.Contrast)
                || !IsLevel(values.Backlight)
                || !IsGain(values.Red)
                || !IsGain(values.Green)
                || !IsGain(values.Blue))
            {
                return null;
            }

            return new DisplaySettings(
                (byte)values.Brightness!.Value,
                (byte)values.Contrast!.Value,
                (byte)values.Backlight!.Value,
                (byte)values.Red!.Value,
                (byte)values.Green!.Value,
                (byte)values.Blue!.Value);
        }

        private static bool IsLevel(int? value)
        {
            return value.HasValue && value.Value >= 0 && value.Value <= EdgeProtocol.MaxLevel;
        }

        private static bool IsGain(int? value)
        {
            return value.HasValue && value.Value >= 0 && value.Value <= byte.MaxValue;
        }

        private static DisplayValuesFile? ToFile(DisplaySettings? values)
        {
            if (values is null)
            {
                return null;
            }

            return new DisplayValuesFile
            {
                Brightness = values.Brightness,
                Contrast = values.Contrast,
                Backlight = values.Backlight,
                Red = values.Red,
                Green = values.Green,
                Blue = values.Blue,
            };
        }

        private static SettingsFile ToFile(AppSettings settings)
        {
            var devices = new List<DeviceFile>();
            foreach (DeviceRecord device in settings.Devices)
            {
                devices.Add(new DeviceFile
                {
                    Id = device.Id,
                    Number = device.Number,
                    LastApplied = ToFile(device.LastApplied),
                    SelectedPresetId = device.SelectedPresetId,
                });
            }

            var presets = new List<PresetFile>();
            foreach (Preset preset in settings.Presets)
            {
                presets.Add(new PresetFile
                {
                    Id = preset.Id,
                    Name = preset.Name,
                    Values = ToFile(preset.Values),
                });
            }

            byte[] key = settings.GetDeviceKey();
            return new SettingsFile
            {
                SchemaVersion = AppSettings.CurrentSchemaVersion,
                ApplyMode = settings.ApplyMode == ApplyMode.Manual ? nameof(ApplyMode.Manual) : nameof(ApplyMode.Auto),
                ApplyDelayMs = settings.ApplyDelayMs,
                Language = settings.Language,
                Theme = ThemeName(settings.Theme),
                DeviceKey = key.Length == 0 ? null : Convert.ToBase64String(key),
                Devices = devices.Count == 0 ? null : devices,
                Gestures = new GestureFile
                {
                    Enabled = settings.Gestures.Enabled,
                    Fingers = settings.Gestures.Fingers,
                    Direction = DirectionName(settings.Gestures.Direction),
                },
                Presets = presets.Count == 0 ? null : presets,
                FirstCloseNoticeShown = settings.FirstCloseNoticeShown ? true : (bool?)null,
                TextSize = TextSizeName(settings.TextSize),
            };
        }

        private static DataContractJsonSerializer CreateSerializer()
        {
            return new DataContractJsonSerializer(typeof(SettingsFile));
        }

        private static byte[] Serialize(SettingsFile file)
        {
            using (var stream = new MemoryStream())
            {
                using (XmlDictionaryWriter writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), ownsStream: false, indent: true))
                {
                    CreateSerializer().WriteObject(writer, file);
                    writer.Flush();
                }

                return stream.ToArray();
            }
        }

        private static bool IsIoException(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException;
        }

        private static bool IsFormatException(Exception ex)
        {
            return ex is SerializationException || ex is XmlException || ex is InvalidCastException || ex is ArgumentException;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                // Best effort only; a leftover temporary file is harmless and overwritten next time.
            }
        }

        /// <summary>Reads and parses the settings file.</summary>
        private SettingsFile? ReadFile()
        {
            var info = new FileInfo(_path);
            if (info.Length == 0 || info.Length > MaxFileBytes)
            {
                return null;
            }

            byte[] content = File.ReadAllBytes(_path);
            try
            {
                using (var stream = new MemoryStream(content, writable: false))
                {
                    return CreateSerializer().ReadObject(stream) as SettingsFile;
                }
            }
            catch (Exception ex) when (IsFormatException(ex))
            {
                return null;
            }
        }

        private SettingsLoadResult CreateDefaults(SettingsLoadStatus status)
        {
            bool saved = TrySave(AppSettings.Default);
            return new SettingsLoadResult(AppSettings.Default, saved ? status : SettingsLoadStatus.Unavailable);
        }

        private SettingsLoadResult RecoverFromCorruptFile()
        {
            try
            {
                // Keep only the most recent bad file for inspection.
                if (File.Exists(_badPath))
                {
                    File.Delete(_badPath);
                }

                File.Move(_path, _badPath);
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                // The corrupt file cannot be moved aside; do not overwrite it.
                return new SettingsLoadResult(AppSettings.Default, SettingsLoadStatus.Unavailable);
            }

            return CreateDefaults(SettingsLoadStatus.RecoveredFromCorruptFile);
        }
    }
}
