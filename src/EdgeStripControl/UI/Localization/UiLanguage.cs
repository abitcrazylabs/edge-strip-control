using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Localization
{
    /// <summary>Switches the interface language: the texts and the matching font.</summary>
    internal static class UiLanguage
    {
        /// <summary>Switches to a language.</summary>
        /// <param name="language">The language code (one of the supported languages).</param>
        public static void Apply(string language)
        {
            StringTable.SetLanguage(language);
            UiFonts.SetLanguage(StringTable.Language);
        }
    }
}
