using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Platform.Touch
{
    /// <summary>
    /// Opens the Windows touch mapping tool, %SystemRoot%\System32\MultiDigiMon.exe -touch, the same tool as Control
    /// Panel &gt; Tablet PC Settings &gt; Setup.
    /// </summary>
    internal sealed class TouchMappingLauncher : ITouchMappingLauncher
    {
        /// <summary>The tool's file name in the Windows system folder.</summary>
        private const string ToolFileName = "MultiDigiMon.exe";

        /// <summary>The only argument: map touch input (not pen input).</summary>
        private const string ToolArguments = "-touch";

        /// <inheritdoc />
        [SuppressMessage(
            "ApiDesign",
            "RS0030:Do not use banned APIs",
            Justification = "Approved exception: starts only System32\\MultiDigiMon.exe with the fixed argument -touch, after the user pressed Adjust…, with UseShellExecute, without waiting.")]
        public bool Open()
        {
            string expected;
            string full;
            try
            {
                string folder = Environment.SystemDirectory;
                if (string.IsNullOrEmpty(folder) || !Path.IsPathRooted(folder))
                {
                    return false;
                }

                expected = Path.Combine(folder, ToolFileName);
                full = Path.GetFullPath(expected);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }
            catch (SecurityException)
            {
                return false;
            }

            // The full path must be exactly the expected one, and the tool must exist (it may be missing on
            // some editions of Windows; the caller then shows instructions instead).
            if (!string.Equals(full, expected, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            {
                return false;
            }

            try
            {
                // Windows handles any elevation the tool asks for; this program never asks for administrator rights.
                var info = new ProcessStartInfo(full, ToolArguments) { UseShellExecute = true };
                using (Process.Start(info))
                {
                    return true;
                }
            }
            catch (Win32Exception)
            {
                return false;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}
