using System.Drawing;

namespace EdgeStripControl.UI.Theme
{
    /// <summary>The colors of one appearance.</summary>
    internal sealed class ThemePalette
    {
        private ThemePalette(bool isDark)
        {
            IsDark = isDark;
        }

        /// <summary>Gets the light palette.</summary>
        public static ThemePalette Light { get; } = new ThemePalette(false)
        {
            WindowBack = Hex(0xF4F4F4),
            CardBack = Hex(0xFFFFFF),
            FieldBack = Hex(0xFAFAFA),
            Border = Hex(0xE2E2E2),
            Text = Hex(0x3C3C3C),
            SubtleText = Hex(0x858585),
            Track = Hex(0xE3E3E3),
            Accent = Hex(0x5B8CC0),
            AccentText = Hex(0xFFFFFF),
            SelectedBack = Hex(0xDCE6F1),
            SelectedText = Hex(0x2F5C8A),
            Hover = Hex(0xEEF1F5),
            WarningBack = Hex(0xFBECEC),
            WarningText = Hex(0xB55A5A),
            InfoBack = Hex(0xEEF3F9),
            InfoText = Hex(0x3D6A99),
            Thumb = Hex(0xFFFFFF),
            ThumbBorder = Hex(0xC8C8C8),
        };

        /// <summary>Gets the dark palette.</summary>
        public static ThemePalette Dark { get; } = new ThemePalette(true)
        {
            WindowBack = Hex(0x202020),
            CardBack = Hex(0x2B2B2B),
            FieldBack = Hex(0x262626),
            Border = Hex(0x3A3A3A),
            Text = Hex(0xD8D8D8),
            SubtleText = Hex(0x9A9A9A),
            Track = Hex(0x444444),
            Accent = Hex(0x7AA3CF),
            AccentText = Hex(0xFFFFFF),
            SelectedBack = Hex(0x33404E),
            SelectedText = Hex(0xCFE0F2),
            Hover = Hex(0x353A40),
            WarningBack = Hex(0x3D2A2A),
            WarningText = Hex(0xE8A3A3),
            InfoBack = Hex(0x2A3440),
            InfoText = Hex(0xA9C4E0),
            Thumb = Hex(0xE2E2E2),
            ThumbBorder = Hex(0xE2E2E2),
        };

        /// <summary>Gets a value indicating whether this is the dark palette.</summary>
        public bool IsDark { get; }

        /// <summary>Gets the window background.</summary>
        public Color WindowBack { get; private set; }

        /// <summary>Gets the card and button background.</summary>
        public Color CardBack { get; private set; }

        /// <summary>Gets the text field and segmented control background.</summary>
        public Color FieldBack { get; private set; }

        /// <summary>Gets the border color.</summary>
        public Color Border { get; private set; }

        /// <summary>Gets the primary text color.</summary>
        public Color Text { get; private set; }

        /// <summary>Gets the secondary text color.</summary>
        public Color SubtleText { get; private set; }

        /// <summary>Gets the slider track and switch (off) color.</summary>
        public Color Track { get; private set; }

        /// <summary>Gets the accent color (slider fill, switch on, primary button).</summary>
        public Color Accent { get; private set; }

        /// <summary>Gets the text color on the accent color.</summary>
        public Color AccentText { get; private set; }

        /// <summary>Gets the background of the selected segment.</summary>
        public Color SelectedBack { get; private set; }

        /// <summary>Gets the text of the selected segment.</summary>
        public Color SelectedText { get; private set; }

        /// <summary>Gets the hover background.</summary>
        public Color Hover { get; private set; }

        /// <summary>Gets the warning background.</summary>
        public Color WarningBack { get; private set; }

        /// <summary>Gets the warning text.</summary>
        public Color WarningText { get; private set; }

        /// <summary>Gets the information banner background.</summary>
        public Color InfoBack { get; private set; }

        /// <summary>Gets the information banner text.</summary>
        public Color InfoText { get; private set; }

        /// <summary>Gets the slider thumb and switch knob (off) color.</summary>
        public Color Thumb { get; private set; }

        /// <summary>Gets the slider thumb border color.</summary>
        public Color ThumbBorder { get; private set; }

        /// <summary>Gets the red slider fill (same in both appearances).</summary>
        public Color RedFill { get; } = Hex(0xC99595);

        /// <summary>Gets the green slider fill (same in both appearances).</summary>
        public Color GreenFill { get; } = Hex(0x93B693);

        /// <summary>Gets the blue slider fill (same in both appearances).</summary>
        public Color BlueFill { get; } = Hex(0x90A8C9);

        /// <summary>Gets the color temperature slider fill (same in both appearances).</summary>
        public Color TemperatureFill { get; } = Hex(0xCF8148);

        /// <summary>Gets the status dot color for "on".</summary>
        public Color DotOn { get; } = Hex(0x7FB383);

        /// <summary>Gets the status dot color for "off".</summary>
        public Color DotOff { get; } = Hex(0xA5A5A5);

        /// <summary>Gets the status dot color for "not connected" (drawn hollow).</summary>
        public Color DotNotConnected { get; } = Hex(0xC9C9C9);

        /// <summary>Mixes a color toward a background, used for disabled controls.</summary>
        /// <param name="color">The color.</param>
        /// <param name="background">The background it is drawn on.</param>
        /// <param name="amount">How much of <paramref name="color"/> remains (0–1).</param>
        /// <returns>The mixed color.</returns>
        public static Color Blend(Color color, Color background, float amount)
        {
            int Mix(int a, int b) => (int)(b + ((a - b) * amount));
            return Color.FromArgb(Mix(color.R, background.R), Mix(color.G, background.G), Mix(color.B, background.B));
        }

        private static Color Hex(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }
}
