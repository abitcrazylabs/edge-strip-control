using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using EdgeStripControl.Core.Protocol;

namespace EdgeStripControl.Diagnostics
{
    /// <summary>
    /// Writes unexpected errors (the ones that show the "unexpected error" message) to
    /// %APPDATA%\EdgeStripControl\error.log, so a problem can be reported with its details.
    /// </summary>
    internal sealed class ErrorLog
    {
        /// <summary>The most lines kept in the file; the oldest entries are dropped first.</summary>
        public const int MaxLines = 1000;

        /// <summary>The file name inside the settings folder.</summary>
        public const string FileName = "error.log";

        private const string TempFileName = "error.log.tmp";
        private const string EntryPrefix = "=== ";
        private const string DateFormat = "yyyy-MM-dd";
        private const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
        private const string ProfileMask = "%USERPROFILE%";

        /// <summary>
        /// Device interface paths (they contain serial numbers), for example \\?\hid#vid_1b1c&amp;pid_1d0d#…
        /// </summary>
        private static readonly Regex DevicePathPattern = new Regex(
            @"\\\\\?\\[^\s'""]+",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(1));

        private readonly object _sync = new object();
        private readonly string _path;
        private readonly string _tempPath;
        private readonly string _version;

        /// <summary>Initializes a new instance of the <see cref="ErrorLog"/> class.</summary>
        /// <param name="directory">The settings folder (%APPDATA%\EdgeStripControl).</param>
        /// <param name="version">The program version written with each entry.</param>
        public ErrorLog(string directory, string version)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("The folder must be given.", nameof(directory));
            }

            _path = Path.Combine(directory, FileName);
            _tempPath = Path.Combine(directory, TempFileName);
            _version = version ?? string.Empty;
        }

        /// <summary>Adds an entry for an unexpected error.</summary>
        /// <param name="error">The error, or <see langword="null"/> if none is known.</param>
        /// <param name="source">Where it was caught, for example "UI thread".</param>
        public void Write(Exception? error, string source)
        {
            try
            {
                lock (_sync)
                {
                    DateTime now = DateTime.Now;
                    List<List<string>> entries = ReadEntries(now.ToString(DateFormat, CultureInfo.InvariantCulture));
                    entries.Add(CreateEntry(now, error, source));
                    WriteEntries(entries);
                }
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                // The log is best effort; the error message is still shown to the user.
            }
        }

        private static bool IsExpected(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is System.Security.SecurityException
                || ex is NotSupportedException
                || ex is ArgumentException
                || ex is RegexMatchTimeoutException;
        }

        private static string Mask(string text)
        {
            string result = text;
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(profile))
            {
                result = ReplaceIgnoreCase(result, profile, ProfileMask);
            }

            return DevicePathPattern.Replace(result, match => DevicePaths.Mask(match.Value));
        }

        private static string ReplaceIgnoreCase(string text, string value, string replacement)
        {
            var result = new StringBuilder(text.Length);
            int start = 0;
            int index;
            while ((index = text.IndexOf(value, start, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                result.Append(text, start, index - start).Append(replacement);
                start = index + value.Length;
            }

            return result.Append(text, start, text.Length - start).ToString();
        }

        private List<string> CreateEntry(DateTime now, Exception? error, string source)
        {
            var lines = new List<string>
            {
                EntryPrefix + now.ToString(TimeFormat, CultureInfo.InvariantCulture) + " " + (source ?? string.Empty),
                "Version " + _version + " · " + Environment.OSVersion.VersionString,
            };

            string details = error is null ? "(no details)" : Mask(error.ToString());
            lines.AddRange(details.Replace("\r\n", "\n").Split('\n'));
            lines.Add(string.Empty);
            return lines;
        }

        /// <summary>
        /// Reads the entries written today; older entries are dropped.
        /// </summary>
        private List<List<string>> ReadEntries(string today)
        {
            var entries = new List<List<string>>();
            if (!File.Exists(_path))
            {
                return entries;
            }

            List<string>? current = null;
            foreach (string line in File.ReadAllLines(_path, Encoding.UTF8))
            {
                if (line.StartsWith(EntryPrefix, StringComparison.Ordinal))
                {
                    bool fromToday = line.StartsWith(EntryPrefix + today, StringComparison.Ordinal);
                    current = fromToday ? new List<string>() : null;
                    if (current is not null)
                    {
                        entries.Add(current);
                    }
                }

                current?.Add(line);
            }

            return entries;
        }

        private void WriteEntries(List<List<string>> entries)
        {
            // Drop the oldest entries until the file fits; a single oversized entry is cut at the end.
            int total = 0;
            foreach (List<string> entry in entries)
            {
                total += entry.Count;
            }

            while (total > MaxLines && entries.Count > 1)
            {
                total -= entries[0].Count;
                entries.RemoveAt(0);
            }

            var lines = new List<string>();
            foreach (List<string> entry in entries)
            {
                lines.AddRange(entry);
            }

            if (lines.Count > MaxLines)
            {
                lines.RemoveRange(MaxLines, lines.Count - MaxLines);
            }

            string? directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Written to a temporary file first, so a crash while writing never leaves half a log.
            File.WriteAllLines(_tempPath, lines, new UTF8Encoding(false));
            if (File.Exists(_path))
            {
                File.Replace(_tempPath, _path, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(_tempPath, _path);
            }
        }
    }
}
