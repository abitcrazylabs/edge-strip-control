using System;
using System.Collections.Generic;
using System.Globalization;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.UI.Localization
{
    /// <summary>The interface languages and their native names.</summary>
    internal static class LanguageNames
    {
        private const string TraditionalChinese = "zh-Hant";
        private const string SimplifiedChinese = "zh-Hans";
        private const string Japanese = "ja";
        private const string Korean = "ko";

        /// <summary>
        /// Gets every language: code and native name, in menu order.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, string>> All { get; } = Array.AsReadOnly(new[]
        {
            new KeyValuePair<string, string>(StringTable.English, "English"),
            new KeyValuePair<string, string>(TraditionalChinese, "繁體中文"),
            new KeyValuePair<string, string>(SimplifiedChinese, "简体中文"),
            new KeyValuePair<string, string>(Japanese, "日本語"),
            new KeyValuePair<string, string>(Korean, "한국어"),
        });

        /// <summary>
        /// Gets the codes of the languages offered in the language menu: every supported language, in development and
        /// release builds alike.
        /// </summary>
        public static IReadOnlyList<string> Available => AppSettings.SupportedLanguages;

        /// <summary>
        /// Returns the native name of a language, or the code itself if it is unknown.
        /// </summary>
        /// <param name="code">The language code.</param>
        /// <returns>The native name.</returns>
        public static string NativeName(string code)
        {
            foreach (KeyValuePair<string, string> language in All)
            {
                if (string.Equals(language.Key, code, StringComparison.Ordinal))
                {
                    return language.Value;
                }
            }

            return code;
        }

        /// <summary>
        /// Chooses the interface language for a Windows display language: Chinese for Taiwan, Hong Kong, Macao, or
        /// the Traditional script → Traditional Chinese; other Chinese → Simplified Chinese; Japanese; Korean;
        /// anything else → English.
        /// </summary>
        /// <param name="culture">The Windows display language, for example <see cref="CultureInfo.CurrentUICulture"/>.</param>
        /// <returns>One of <see cref="AppSettings.SupportedLanguages"/>.</returns>
        public static string FromWindows(CultureInfo culture)
        {
            string name = culture?.Name ?? string.Empty;
            if (IsLanguage(name, "zh"))
            {
                bool traditional = name.IndexOf("-Hant", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.EndsWith("-TW", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("-HK", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("-MO", StringComparison.OrdinalIgnoreCase);
                return traditional ? TraditionalChinese : SimplifiedChinese;
            }

            if (IsLanguage(name, Japanese))
            {
                return Japanese;
            }

            if (IsLanguage(name, Korean))
            {
                return Korean;
            }

            return StringTable.English;
        }

        /// <summary>
        /// Returns whether a culture name is the language <paramref name="language"/> itself or one of its regional
        /// forms (for example "ko" or "ko-KR", but not "kok").
        /// </summary>
        private static bool IsLanguage(string name, string language)
        {
            return string.Equals(name, language, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase);
        }
    }
}
