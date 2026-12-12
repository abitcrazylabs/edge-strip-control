using System;
using System.Collections.Generic;
using System.Globalization;

namespace EdgeStripControl.Core.Model
{
    /// <summary>The display picture values held by the device.</summary>
    internal sealed class DisplaySettings : IEquatable<DisplaySettings>
    {
        /// <summary>Initializes a new instance of the <see cref="DisplaySettings"/> class.</summary>
        /// <param name="brightness">Brightness, 0–100.</param>
        /// <param name="contrast">Contrast, 0–100.</param>
        /// <param name="backlight">Backlight, 0–100.</param>
        /// <param name="red">Red gain, 0–255.</param>
        /// <param name="green">Green gain, 0–255.</param>
        /// <param name="blue">Blue gain, 0–255.</param>
        /// <exception cref="ArgumentOutOfRangeException">A level is greater than 100.</exception>
        public DisplaySettings(byte brightness, byte contrast, byte backlight, byte red, byte green, byte blue)
        {
            Brightness = CheckLevel(brightness, nameof(brightness));
            Contrast = CheckLevel(contrast, nameof(contrast));
            Backlight = CheckLevel(backlight, nameof(backlight));
            Red = red;
            Green = green;
            Blue = blue;
        }

        /// <summary>Gets the brightness (0–100).</summary>
        public byte Brightness { get; }

        /// <summary>Gets the contrast (0–100).</summary>
        public byte Contrast { get; }

        /// <summary>Gets the backlight (0–100).</summary>
        public byte Backlight { get; }

        /// <summary>Gets the red gain (0–255).</summary>
        public byte Red { get; }

        /// <summary>Gets the green gain (0–255).</summary>
        public byte Green { get; }

        /// <summary>Gets the blue gain (0–255).</summary>
        public byte Blue { get; }

        /// <summary>
        /// Returns whether <paramref name="value"/> is a legal brightness, contrast, or backlight level.
        /// </summary>
        /// <param name="value">The level to check.</param>
        /// <returns><see langword="true"/> if the level is 0–100; otherwise <see langword="false"/>.</returns>
        public static bool IsValidLevel(byte value)
        {
            return value <= Protocol.EdgeProtocol.MaxLevel;
        }

        /// <summary>
        /// Gets all settings in write order: brightness, contrast, backlight, red, green, blue.
        /// </summary>
        public static IReadOnlyList<DisplaySetting> AllSettings { get; } = Array.AsReadOnly(new[]
        {
            DisplaySetting.Brightness,
            DisplaySetting.Contrast,
            DisplaySetting.Backlight,
            DisplaySetting.Red,
            DisplaySetting.Green,
            DisplaySetting.Blue,
        });

        /// <summary>
        /// Returns the highest legal value of a setting.
        /// </summary>
        /// <param name="setting">The setting.</param>
        /// <returns>100 for brightness, contrast, and backlight; 255 for the RGB gains.</returns>
        public static byte MaxValue(DisplaySetting setting)
        {
            return setting == DisplaySetting.Brightness || setting == DisplaySetting.Contrast || setting == DisplaySetting.Backlight
                ? Protocol.EdgeProtocol.MaxLevel
                : byte.MaxValue;
        }

        /// <summary>Returns the value of one setting.</summary>
        /// <param name="setting">The setting.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="setting"/> is not defined.</exception>
        public byte Get(DisplaySetting setting)
        {
            return setting switch
            {
                DisplaySetting.Brightness => Brightness,
                DisplaySetting.Contrast => Contrast,
                DisplaySetting.Backlight => Backlight,
                DisplaySetting.Red => Red,
                DisplaySetting.Green => Green,
                DisplaySetting.Blue => Blue,
                _ => throw new ArgumentOutOfRangeException(nameof(setting), setting, "Unknown display setting."),
            };
        }

        /// <summary>Returns a copy with one setting changed.</summary>
        /// <param name="setting">The setting to change.</param>
        /// <param name="value">The new value.</param>
        /// <returns>The new instance (or this instance if nothing changed).</returns>
        public DisplaySettings With(DisplaySetting setting, byte value)
        {
            byte max = MaxValue(setting);
            byte v = value > max ? max : value;
            if (Get(setting) == v)
            {
                return this;
            }

            return new DisplaySettings(
                setting == DisplaySetting.Brightness ? v : Brightness,
                setting == DisplaySetting.Contrast ? v : Contrast,
                setting == DisplaySetting.Backlight ? v : Backlight,
                setting == DisplaySetting.Red ? v : Red,
                setting == DisplaySetting.Green ? v : Green,
                setting == DisplaySetting.Blue ? v : Blue);
        }

        /// <inheritdoc />
        public bool Equals(DisplaySettings? other)
        {
            return other is not null
                && Brightness == other.Brightness
                && Contrast == other.Contrast
                && Backlight == other.Backlight
                && Red == other.Red
                && Green == other.Green
                && Blue == other.Blue;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return Equals(obj as DisplaySettings);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return Brightness | (Contrast << 8) | (Backlight << 16) | ((Red ^ Green ^ Blue) << 24);
        }

        /// <summary>
        /// Returns the values in a fixed, culture-independent form for diagnostics.
        /// </summary>
        /// <returns>A text such as "Brightness=50 Contrast=50 Backlight=50 R=128 G=128 B=128".</returns>
        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Brightness={0} Contrast={1} Backlight={2} R={3} G={4} B={5}",
                Brightness,
                Contrast,
                Backlight,
                Red,
                Green,
                Blue);
        }

        private static byte CheckLevel(byte value, string name)
        {
            if (!IsValidLevel(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Levels must be 0-100.");
            }

            return value;
        }
    }
}
