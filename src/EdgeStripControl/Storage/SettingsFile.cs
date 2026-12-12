using System.Collections.Generic;
using System.Runtime.Serialization;

namespace EdgeStripControl.Storage
{
    /// <summary>On-disk JSON shape of settings.json.</summary>
    [DataContract]
    internal sealed class SettingsFile
    {
        /// <summary>
        /// Gets or sets the settings file format version.
        /// </summary>
        [DataMember(Name = "schemaVersion", Order = 0, EmitDefaultValue = false)]
        public int? SchemaVersion { get; set; }

        /// <summary>
        /// Gets or sets the apply mode ("Auto" or "Manual").
        /// </summary>
        [DataMember(Name = "applyMode", Order = 1, EmitDefaultValue = false)]
        public string? ApplyMode { get; set; }

        /// <summary>
        /// Gets or sets the automatic apply delay in milliseconds.
        /// </summary>
        [DataMember(Name = "applyDelayMs", Order = 2, EmitDefaultValue = false)]
        public int? ApplyDelayMs { get; set; }

        /// <summary>
        /// Gets or sets the interface language ("en", "zh-Hant", "zh-Hans", "ja", or "ko").
        /// </summary>
        [DataMember(Name = "language", Order = 3, EmitDefaultValue = false)]
        public string? Language { get; set; }

        /// <summary>
        /// Gets or sets the appearance ("system", "light", or "dark").
        /// </summary>
        [DataMember(Name = "theme", Order = 4, EmitDefaultValue = false)]
        public string? Theme { get; set; }

        /// <summary>
        /// Gets or sets the random key for device ID hashes (32 bytes, Base64).
        /// </summary>
        [DataMember(Name = "deviceKey", Order = 5, EmitDefaultValue = false)]
        public string? DeviceKey { get; set; }

        /// <summary>
        /// Gets or sets the remembered devices.
        /// </summary>
        [DataMember(Name = "devices", Order = 6, EmitDefaultValue = false)]
        public List<DeviceFile>? Devices { get; set; }

        /// <summary>
        /// Gets or sets the swipe gesture settings.
        /// </summary>
        [DataMember(Name = "gestures", Order = 7, EmitDefaultValue = false)]
        public GestureFile? Gestures { get; set; }

        /// <summary>
        /// Gets or sets the user presets.
        /// </summary>
        [DataMember(Name = "presets", Order = 8, EmitDefaultValue = false)]
        public List<PresetFile>? Presets { get; set; }

        /// <summary>
        /// Gets or sets whether the "still running in the notification area" notice was shown.
        /// </summary>
        [DataMember(Name = "firstCloseNoticeShown", Order = 9, EmitDefaultValue = false)]
        public bool? FirstCloseNoticeShown { get; set; }

        /// <summary>
        /// Gets or sets the text size ("small", "medium", or "large").
        /// </summary>
        [DataMember(Name = "textSize", Order = 10, EmitDefaultValue = false)]
        public string? TextSize { get; set; }
    }

    /// <summary>On-disk shape of one remembered device.</summary>
    [DataContract]
    internal sealed class DeviceFile
    {
        /// <summary>Gets or sets the device ID (HMAC-SHA256 of the serial number, hexadecimal).</summary>
        [DataMember(Name = "id", Order = 0, EmitDefaultValue = false)]
        public string? Id { get; set; }

        /// <summary>Gets or sets the device number (#1, #2…).</summary>
        [DataMember(Name = "number", Order = 1, EmitDefaultValue = false)]
        public int? Number { get; set; }

        /// <summary>Gets or sets the values last confirmed on the device.</summary>
        [DataMember(Name = "lastApplied", Order = 2, EmitDefaultValue = false)]
        public DisplayValuesFile? LastApplied { get; set; }

        /// <summary>Gets or sets the values of "My initial values" written by earlier development builds.</summary>
        [DataMember(Name = "initialSnapshot", Order = 3, EmitDefaultValue = false)]
        public DisplayValuesFile? InitialSnapshot { get; set; }

        /// <summary>Gets or sets the ID of the preset last chosen for this device.</summary>
        [DataMember(Name = "selectedPresetId", Order = 4, EmitDefaultValue = false)]
        public string? SelectedPresetId { get; set; }
    }

    /// <summary>
    /// On-disk shape of the swipe gesture settings.
    /// </summary>
    [DataContract]
    internal sealed class GestureFile
    {
        /// <summary>Gets or sets whether the gesture is on.</summary>
        [DataMember(Name = "enabled", Order = 0)]
        public bool? Enabled { get; set; }

        /// <summary>Gets or sets the number of fingers (3–5).</summary>
        [DataMember(Name = "fingers", Order = 1)]
        public int? Fingers { get; set; }

        /// <summary>Gets or sets the direction ("down", "up", "left", or "right").</summary>
        [DataMember(Name = "direction", Order = 2)]
        public string? Direction { get; set; }
    }

    /// <summary>
    /// On-disk shape of one user preset.
    /// </summary>
    [DataContract]
    internal sealed class PresetFile
    {
        /// <summary>Gets or sets the preset ID ("u" + 8 hexadecimal digits).</summary>
        [DataMember(Name = "id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>Gets or sets the name entered by the user.</summary>
        [DataMember(Name = "name", Order = 1)]
        public string? Name { get; set; }

        /// <summary>Gets or sets the six display values.</summary>
        [DataMember(Name = "values", Order = 2)]
        public DisplayValuesFile? Values { get; set; }
    }

    /// <summary>
    /// On-disk shape of the six display values.
    /// </summary>
    [DataContract]
    internal sealed class DisplayValuesFile
    {
        /// <summary>Gets or sets the brightness (0–100).</summary>
        [DataMember(Name = "brightness", Order = 0)]
        public int? Brightness { get; set; }

        /// <summary>Gets or sets the contrast (0–100).</summary>
        [DataMember(Name = "contrast", Order = 1)]
        public int? Contrast { get; set; }

        /// <summary>Gets or sets the backlight (0–100).</summary>
        [DataMember(Name = "backlight", Order = 2)]
        public int? Backlight { get; set; }

        /// <summary>Gets or sets the red gain (0–255).</summary>
        [DataMember(Name = "red", Order = 3)]
        public int? Red { get; set; }

        /// <summary>Gets or sets the green gain (0–255).</summary>
        [DataMember(Name = "green", Order = 4)]
        public int? Green { get; set; }

        /// <summary>Gets or sets the blue gain (0–255).</summary>
        [DataMember(Name = "blue", Order = 5)]
        public int? Blue { get; set; }
    }
}
