using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Resources;
using System.Text;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.UI.Localization
{
    /// <summary>Looks up user-facing texts in the string tables embedded in the main executable.</summary>
    internal static class StringTable
    {
        /// <summary>The code of the default language.</summary>
        public const string English = "en";

        private const string ResourcePrefix = "EdgeStripControl.UI.Resources.Strings";
        private const string StringTypeName = "ResourceTypeCode.String";

        private static readonly Dictionary<string, string> EnglishTexts = Load(ResourcePrefix + ".resources");
        private static Dictionary<string, string> _current = EnglishTexts;

        /// <summary>
        /// Gets the code of the current language (for example "en" or "zh-Hant").
        /// </summary>
        public static string Language { get; private set; } = English;

        /// <summary>Switches the language.</summary>
        /// <param name="language">The language code.</param>
        public static void SetLanguage(string language)
        {
            if (!AppSettings.IsValidLanguage(language) || string.Equals(language, English, StringComparison.Ordinal))
            {
                _current = EnglishTexts;
                Language = English;
                return;
            }

            Dictionary<string, string> texts = Load(ResourcePrefix + "-" + language + ".resources");
            _current = texts.Count > 0 ? texts : EnglishTexts;
            Language = texts.Count > 0 ? language : English;
        }

        /// <summary>
        /// Returns the text for a key in the current language, or in English if the current language has none.
        /// </summary>
        /// <param name="key">The resource key.</param>
        /// <returns>The text; the key itself if no language has it (a programming error).</returns>
        public static string Get(string key)
        {
            if (_current.TryGetValue(key, out string? text) || EnglishTexts.TryGetValue(key, out text))
            {
                return text;
            }

            return key;
        }

        private static Dictionary<string, string> Load(string resourceName)
        {
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            Stream? stream = typeof(StringTable).Assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                return texts;
            }

            using (var reader = new ResourceReader(stream))
            {
                var keys = new List<string>();
                IDictionaryEnumerator entries = reader.GetEnumerator();
                while (entries.MoveNext())
                {
                    if (entries.Key is string key)
                    {
                        keys.Add(key);
                    }
                }

                foreach (string key in keys)
                {
                    reader.GetResourceData(key, out string type, out byte[] data);
                    if (!string.Equals(type, StringTypeName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // A string resource is stored as a length-prefixed UTF-8 string (BinaryWriter format).
                    using (var binary = new BinaryReader(new MemoryStream(data, writable: false), Encoding.UTF8))
                    {
                        texts[key] = binary.ReadString();
                    }
                }
            }

            return texts;
        }
    }
}
