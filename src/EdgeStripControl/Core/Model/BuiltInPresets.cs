using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// The built-in presets, identified by fixed IDs; their names are looked up in the current language.
    /// </summary>
    internal static class BuiltInPresets
    {
        /// <summary>ID of the factory defaults.</summary>
        public const string DefaultId = "default";

        /// <summary>ID of "Vivid".</summary>
        public const string VividId = "vivid";

        /// <summary>ID of "Cinema".</summary>
        public const string CinemaId = "cinema";

        /// <summary>ID of "Documents".</summary>
        public const string OfficeId = "office";

        /// <summary>ID of "Low blue light".</summary>
        public const string LowBlueId = "lowBlue";

        /// <summary>ID of "Evening comfort".</summary>
        public const string EveningId = "evening";

        /// <summary>ID of "Cool and clear".</summary>
        public const string CoolId = "cool";

        /// <summary>ID of "Low-light panel".</summary>
        public const string LowLightId = "lowLight";

        /// <summary>Gets the built-in presets in menu order.</summary>
        public static IReadOnlyList<Preset> All { get; } = Array.AsReadOnly(new[]
        {
            // Factory defaults listed in the Corsair XENEON EDGE manual.
            Preset.BuiltIn(DefaultId, new DisplaySettings(50, 50, 95, 151, 127, 139)),

            // Bright room: higher contrast and backlight, factory white balance.
            Preset.BuiltIn(VividId, new DisplaySettings(52, 60, 80, 151, 127, 139)),

            // Dark room: deeper black level, lower backlight, warm.
            Preset.BuiltIn(CinemaId, new DisplaySettings(48, 55, 30, 151, 125, 118)),

            // Long reading sessions: moderate backlight, slightly warm.
            Preset.BuiltIn(OfficeId, new DisplaySettings(42, 52, 38, 151, 126, 130)),

            // Reduced blue channel.
            Preset.BuiltIn(LowBlueId, new DisplaySettings(50, 48, 35, 151, 120, 100)),

            // Dim evening use: lowest backlight, warmest.
            Preset.BuiltIn(EveningId, new DisplaySettings(46, 45, 15, 151, 110, 78)),

            // Cool white balance with high contrast; blue gain above the factory value.
            Preset.BuiltIn(CoolId, new DisplaySettings(50, 65, 60, 132, 127, 145)),

            // Dim control panel (for example, game control apps).
            Preset.BuiltIn(LowLightId, new DisplaySettings(35, 50, 15, 150, 127, 140)),
        });

        /// <summary>Returns the built-in preset with an ID, or <see langword="null"/>.</summary>
        /// <param name="id">The ID.</param>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public static Preset? Find(string? id)
        {
            foreach (Preset preset in All)
            {
                if (string.Equals(preset.Id, id, StringComparison.Ordinal))
                {
                    return preset;
                }
            }

            return null;
        }
    }
}
