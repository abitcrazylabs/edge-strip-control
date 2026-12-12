using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// One of the two places that start anything outside the program: it opens one of two hard-coded web pages in the
    /// default browser, or the settings folder in File Explorer, and only after the user pressed a button.
    /// </summary>
    internal sealed class ShellLauncher : IShellLauncher
    {
        /// <summary>The project's GitHub Releases page, opened by Check for updates (the program itself never uses the network).</summary>
        private const string ReleasesPageUrl = "https://github.com/abitcrazylabs/edge-strip-control/releases";

        /// <summary>The project's GitHub page.</summary>
        private const string ProjectPageAddress = "https://github.com/abitcrazylabs/edge-strip-control";

        private readonly string _settingsFolder;

        /// <summary>Initializes a new instance of the <see cref="ShellLauncher"/> class.</summary>
        /// <param name="settingsFolder">The settings folder (%APPDATA%\EdgeStripControl), from the composition root.</param>
        public ShellLauncher(string settingsFolder)
        {
            if (string.IsNullOrEmpty(settingsFolder) || !Path.IsPathRooted(settingsFolder))
            {
                throw new ArgumentException("The settings folder must be a full path.", nameof(settingsFolder));
            }

            _settingsFolder = Path.GetFullPath(settingsFolder);
        }

        /// <inheritdoc />
        public string ProjectPageUrl => ProjectPageAddress;

        /// <inheritdoc />
        [SuppressMessage(
            "ApiDesign",
            "RS0030:Do not use banned APIs",
            Justification = "Approved exception: opens only the two hard-coded pages or the settings folder, after a user action, with UseShellExecute and no arguments.")]
        public bool Open(ShellTarget target)
        {
            string location;
            switch (target)
            {
                case ShellTarget.ReleasesPage:
                    location = ReleasesPageUrl;
                    break;
                case ShellTarget.ProjectPage:
                    location = ProjectPageAddress;
                    break;
                case ShellTarget.SettingsFolder:
                    // Opened only if it is exactly the settings folder and exists (File Explorer shows it).
                    location = _settingsFolder;
                    if (!Directory.Exists(location))
                    {
                        return false;
                    }

                    break;
                default:
                    return false;
            }

            // Exact match against the fixed values; nothing else is ever started.
            bool allowed = string.Equals(location, ReleasesPageUrl, StringComparison.Ordinal)
                || string.Equals(location, ProjectPageAddress, StringComparison.Ordinal)
                || string.Equals(location, _settingsFolder, StringComparison.Ordinal);
            if (!allowed)
            {
                return false;
            }

            try
            {
                var info = new ProcessStartInfo(location) { UseShellExecute = true };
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
        }
    }
}
