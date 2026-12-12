using System;
using System.Drawing;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.UI.Theme
{
    /// <summary>
    /// The interface font for the current language: Segoe UI, or the Windows font made for Chinese, Japanese, or
    /// Korean text, at the chosen text size (9, 10, or 11 points).
    /// </summary>
    internal static class UiFonts
    {
        /// <summary>The text size the layout lengths are given for: 9 points.</summary>
        public const float BaseSizeInPoints = 9F;

        private const string LatinFamily = "Segoe UI";

        private static Func<int>? _systemDpiSource;

        /// <summary>
        /// Gets the font family of the current language.
        /// </summary>
        public static string FamilyName { get; private set; } = LatinFamily;

        /// <summary>
        /// Gets the chosen text size.
        /// </summary>
        public static TextSize TextSize { get; private set; } = TextSize.Medium;

        /// <summary>
        /// Gets the chosen font size in points: 9, 10, or 11. Windows turns point sizes into pixels for the system
        /// DPI (144 at 150% on the primary monitor), not for the monitor a window is on: a 9-point font measured 25
        /// px on both a 144-DPI and a 96-DPI monitor.
        /// </summary>
        public static float SizeInPoints => TextSize switch
        {
            TextSize.Small => 9F,
            TextSize.Large => 11F,
            _ => 10F,
        };

        /// <summary>
        /// Gets how much larger than the 9-point layout everything is drawn (1 for small text).
        /// </summary>
        public static float Scale => SizeInPoints / BaseSizeInPoints;

        /// <summary>Chooses the text size.</summary>
        /// <param name="size">The text size.</param>
        public static void SetTextSize(TextSize size)
        {
            TextSize = AppSettings.IsValidTextSize(size) ? size : TextSize.Medium;
        }

        /// <summary>Sets where the system DPI is read from (<c>ISystemAppearance.SystemDpi</c>).</summary>
        /// <param name="source">Returns the system DPI, or 0 when it is not known.</param>
        public static void SetSystemDpiSource(Func<int> source)
        {
            _systemDpiSource = source;
        }

        /// <summary>
        /// Scales a layout length given for 9-point text (in logical 96-DPI units) to the chosen text size.
        /// </summary>
        /// <param name="logical">The length for 9-point text.</param>
        /// <returns>The length for the chosen text size, in logical units.</returns>
        public static int ScaleLogical(int logical)
        {
            return (int)Math.Round(logical * Scale, MidpointRounding.AwayFromZero);
        }

        /// <summary>Chooses the font family for a language.</summary>
        /// <param name="language">The language code.</param>
        public static void SetLanguage(string language)
        {
            string family = language switch
            {
                "zh-Hant" => "Microsoft JhengHei UI",
                "zh-Hans" => "Microsoft YaHei UI",
                "ja" => "Yu Gothic UI",
                "ko" => "Malgun Gothic",
                _ => LatinFamily,
            };
            FamilyName = IsInstalled(family) ? family : LatinFamily;
        }

        /// <summary>
        /// Creates the window font for a window on a monitor with <paramref name="deviceDpi"/>: the font of the
        /// language at <see cref="SizeInPoints"/> × window DPI ÷ system DPI (×1 on the primary monitor, ×2/3 on a
        /// 100% monitor when the system is at 150%).
        /// </summary>
        /// <param name="deviceDpi">The DPI of the window's monitor (<c>Control.DeviceDpi</c>).</param>
        /// <returns>The font.</returns>
        public static Font CreateWindowFont(int deviceDpi)
        {
            return new Font(FamilyName, WindowSizeInPoints(deviceDpi), FontStyle.Regular, GraphicsUnit.Point);
        }

        /// <summary>
        /// Returns whether <paramref name="font"/> is the window font of the current language for a window on a
        /// monitor with <paramref name="deviceDpi"/> (family, size, and style).
        /// </summary>
        /// <param name="font">The font in use.</param>
        /// <param name="deviceDpi">The DPI of the window's monitor.</param>
        /// <returns><see langword="true"/> if the font matches.</returns>
        public static bool IsWindowFont(Font font, int deviceDpi)
        {
            return font is not null
                && font.Unit == GraphicsUnit.Point
                && font.Style == FontStyle.Regular
                && Math.Abs(font.Size - WindowSizeInPoints(deviceDpi)) < 0.01f
                && string.Equals(font.Name, FamilyName, StringComparison.OrdinalIgnoreCase);
        }

        private static float WindowSizeInPoints(int deviceDpi)
        {
            int systemDpi = _systemDpiSource?.Invoke() ?? 0;
            return deviceDpi > 0 && systemDpi > 0 ? SizeInPoints * deviceDpi / systemDpi : SizeInPoints;
        }

        /// <summary>
        /// Creates the interface font at a size in points (used for the tray menu, which follows the Windows menu
        /// font size).
        /// </summary>
        /// <param name="sizeInPoints">The size in points.</param>
        /// <returns>The font.</returns>
        public static Font CreateInPoints(float sizeInPoints)
        {
            return new Font(FamilyName, sizeInPoints, FontStyle.Regular, GraphicsUnit.Point);
        }

        private static bool IsInstalled(string family)
        {
            // A font whose family is not installed silently becomes another family.
            using (var font = new Font(family, BaseSizeInPoints, FontStyle.Regular, GraphicsUnit.Point))
            {
                return string.Equals(font.Name, family, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
