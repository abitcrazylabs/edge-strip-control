using System;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Pure rules for starting with Windows: the command written to the Run value, whether a Run value belongs to
    /// this executable, and how to read the Windows Startup apps setting.
    /// </summary>
    internal static class StartupCommand
    {
        /// <summary>
        /// Builds the Run value for an executable: its full path in quotes, without arguments (the program starts in the
        /// notification area anyway).
        /// </summary>
        /// <param name="executablePath">The full path of the executable.</param>
        /// <returns>The command, for example <c>"C:\Tools\EdgeStripControl.exe"</c>.</returns>
        public static string Build(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath))
            {
                throw new ArgumentException("The executable path is required.", nameof(executablePath));
            }

            return "\"" + executablePath + "\"";
        }

        /// <summary>Returns whether a Run value starts the given executable.</summary>
        /// <param name="command">The Run value, or <see langword="null"/> when there is none.</param>
        /// <param name="executablePath">The full path of the running executable.</param>
        /// <returns><see langword="true"/> if the value starts this executable.</returns>
        public static bool Matches(string? command, string executablePath)
        {
            if (command is null || string.IsNullOrEmpty(executablePath))
            {
                return false;
            }

            string text = command.Trim();
            string path;
            if (text.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = text.IndexOf('"', 1);
                if (end < 0)
                {
                    return false;
                }

                path = text.Substring(1, end - 1);
            }
            else
            {
                path = text;
            }

            return string.Equals(path, executablePath, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Reads a value of HKCU\...\Explorer\StartupApproved\Run.</summary>
        /// <param name="approved">The binary value, or <see langword="null"/> when there is none.</param>
        /// <returns><see langword="true"/> if Windows turned the program off.</returns>
        public static bool IsDisabledByWindows(byte[]? approved)
        {
            return approved is not null && approved.Length > 0 && (approved[0] & 0x01) != 0;
        }

        /// <summary>
        /// Combines the Run value and the Windows Startup apps setting into what the Settings page shows.
        /// </summary>
        /// <param name="command">The Run value, or <see langword="null"/> when there is none.</param>
        /// <param name="executablePath">The full path of the running executable.</param>
        /// <param name="approved">The StartupApproved value, or <see langword="null"/> when there is none.</param>
        /// <returns>The state.</returns>
        public static StartupState Evaluate(string? command, string executablePath, byte[]? approved)
        {
            if (command is null)
            {
                return StartupState.Off;
            }

            if (!Matches(command, executablePath))
            {
                return StartupState.OtherLocation;
            }

            return IsDisabledByWindows(approved) ? StartupState.DisabledByWindows : StartupState.On;
        }
    }
}
