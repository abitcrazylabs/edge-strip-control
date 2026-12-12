using System;
using System.Globalization;
using System.Text;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Where a preset comes from.
    /// </summary>
    internal enum PresetKind
    {
        /// <summary>Built into the program; identified by a fixed ID, name shown in the current language.</summary>
        BuiltIn = 0,

        /// <summary>Saved by the user; the name is shown as entered.</summary>
        User = 1,

        /// <summary>"My initial values": the values read when the device last connected (memory only).</summary>
        Initial = 2,
    }

    /// <summary>A named set of the six display values.</summary>
    internal sealed class Preset
    {
        /// <summary>The ID of "My initial values".</summary>
        public const string InitialId = "initial";

        /// <summary>Longest user preset name, in characters (text elements).</summary>
        public const int MaxNameLength = 32;

        private const string UserIdPrefix = "u";
        private const int UserIdHexLength = 8;

        private Preset(string id, PresetKind kind, string? name, DisplaySettings values)
        {
            Id = id;
            Kind = kind;
            Name = name;
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        /// <summary>
        /// Gets the ID: a built-in ID, <see cref="InitialId"/>, or a user ID ("u" + 8 hexadecimal digits).
        /// </summary>
        public string Id { get; }

        /// <summary>Gets where the preset comes from.</summary>
        public PresetKind Kind { get; }

        /// <summary>
        /// Gets the name entered by the user, or <see langword="null"/> for built-in presets and "My initial values".
        /// </summary>
        public string? Name { get; }

        /// <summary>Gets the display values.</summary>
        public DisplaySettings Values { get; }

        /// <summary>Gets a value indicating whether the preset can be renamed or deleted.</summary>
        public bool IsEditable => Kind == PresetKind.User;

        /// <summary>
        /// Creates a built-in preset.
        /// </summary>
        /// <param name="id">The fixed ID.</param>
        /// <param name="values">The values.</param>
        /// <returns>The preset.</returns>
        public static Preset BuiltIn(string id, DisplaySettings values)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A built-in preset needs an ID.", nameof(id));
            }

            return new Preset(id, PresetKind.BuiltIn, null, values);
        }

        /// <summary>
        /// Creates the "My initial values" preset of a device.
        /// </summary>
        /// <param name="values">The values read when the device connected.</param>
        /// <returns>The preset.</returns>
        public static Preset Initial(DisplaySettings values)
        {
            return new Preset(InitialId, PresetKind.Initial, null, values);
        }

        /// <summary>
        /// Creates a user preset, or returns <see langword="null"/> if the ID or name is not valid.
        /// </summary>
        /// <param name="id">The user ID.</param>
        /// <param name="name">The name (trimmed; 1–32 characters, no control characters).</param>
        /// <param name="values">The values.</param>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public static Preset? TryCreateUser(string? id, string? name, DisplaySettings? values)
        {
            string? cleaned = NormalizeName(name);
            if (!IsUserId(id) || cleaned is null || values is null)
            {
                return null;
            }

            return new Preset(id!, PresetKind.User, cleaned, values);
        }

        /// <summary>Returns whether <paramref name="id"/> has the form of a user preset ID.</summary>
        /// <param name="id">The text to check.</param>
        /// <returns><see langword="true"/> if it is "u" followed by 8 lowercase hexadecimal digits.</returns>
        public static bool IsUserId(string? id)
        {
            if (id is null || id.Length != UserIdPrefix.Length + UserIdHexLength || !id.StartsWith(UserIdPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            for (int i = UserIdPrefix.Length; i < id.Length; i++)
            {
                char c = id[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!hex)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Builds a user preset ID from 4 random bytes.
        /// </summary>
        /// <param name="random">Four random bytes.</param>
        /// <returns>The ID ("u" + 8 hexadecimal digits).</returns>
        public static string UserIdFrom(byte[] random)
        {
            if (random is null || random.Length != UserIdHexLength / 2)
            {
                throw new ArgumentException("Four random bytes are required.", nameof(random));
            }

            var text = new StringBuilder(UserIdPrefix, UserIdPrefix.Length + UserIdHexLength);
            foreach (byte b in random)
            {
                text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }

        /// <summary>
        /// Trims a preset name and checks it: 1–32 characters (text elements) and no control characters.
        /// </summary>
        /// <param name="name">The name as entered.</param>
        /// <returns>The trimmed name, or <see langword="null"/> if it is not allowed.</returns>
        public static string? NormalizeName(string? name)
        {
            if (name is null)
            {
                return null;
            }

            string trimmed = name.Trim();
            if (trimmed.Length == 0 || new StringInfo(trimmed).LengthInTextElements > MaxNameLength)
            {
                return null;
            }

            foreach (char c in trimmed)
            {
                if (char.IsControl(c))
                {
                    return null;
                }
            }

            return trimmed;
        }

        /// <summary>Returns whether two preset names are the same (case-insensitive).</summary>
        /// <param name="a">The first name.</param>
        /// <param name="b">The second name.</param>
        /// <returns><see langword="true"/> if they match.</returns>
        public static bool SameName(string? a, string? b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a copy of a user preset with another name.
        /// </summary>
        /// <param name="name">The new (normalized) name.</param>
        /// <returns>The new preset.</returns>
        public Preset WithName(string name)
        {
            if (Kind != PresetKind.User || NormalizeName(name) is not string cleaned)
            {
                throw new InvalidOperationException("Only user presets can be renamed, with a valid name.");
            }

            return new Preset(Id, Kind, cleaned, Values);
        }

        /// <summary>
        /// Returns a copy of a user preset with other values.
        /// </summary>
        /// <param name="values">The new values.</param>
        /// <returns>The new preset.</returns>
        public Preset WithValues(DisplaySettings values)
        {
            if (Kind != PresetKind.User)
            {
                throw new InvalidOperationException("Only user presets can be changed.");
            }

            return new Preset(Id, Kind, Name, values);
        }
    }
}
