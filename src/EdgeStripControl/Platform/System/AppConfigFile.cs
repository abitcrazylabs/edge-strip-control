using System;
using System.IO;
using System.Security;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// Restores the application configuration file (EdgeStripControl.exe.config) next to the executable when it is
    /// missing.
    /// </summary>
    internal sealed class AppConfigFile
    {
        /// <summary>The name of the embedded copy of App.config (fixed in the project file).</summary>
        private const string ResourceName = "EdgeStripControl.App.config";

        /// <summary>The file name the runtime adds to the executable path for its configuration file.</summary>
        private const string ConfigurationSuffix = ".config";

        private readonly string _executablePath;
        private readonly string _configurationPath;

        /// <summary>Initializes a new instance of the <see cref="AppConfigFile"/> class.</summary>
        /// <param name="executablePath">The full path of the running executable, from the composition root.</param>
        /// <param name="configurationPath">The configuration file the runtime reads for this application domain, from the composition root.</param>
        public AppConfigFile(string executablePath, string configurationPath)
        {
            if (string.IsNullOrEmpty(executablePath) || !Path.IsPathRooted(executablePath))
            {
                throw new ArgumentException("A full executable path is required.", nameof(executablePath));
            }

            _executablePath = executablePath;
            _configurationPath = configurationPath ?? string.Empty;
        }

        /// <summary>Creates the configuration file next to the executable if it does not exist.</summary>
        /// <returns>What happened to the file.</returns>
        public AppConfigStatus EnsureExists()
        {
            string path = _executablePath + ConfigurationSuffix;

            // Only the file the runtime itself reads for this executable is ever written.
            if (!IsSamePath(_configurationPath, path))
            {
                return AppConfigStatus.NotChecked;
            }

            if (File.Exists(path))
            {
                return AppConfigStatus.Present;
            }

            byte[]? content = ReadEmbeddedContent();
            if (content is null || content.Length == 0)
            {
                return AppConfigStatus.CreateFailed;
            }

            bool created = false;
            try
            {
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    stream.Write(content, 0, content.Length);
                    stream.Flush(flushToDisk: true);
                }

                return AppConfigStatus.Created;
            }
            catch (IOException) when (!created && File.Exists(path))
            {
                // The file appeared after the check above; it is left as it is.
                return AppConfigStatus.Present;
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                if (created)
                {
                    DeleteIncompleteFile(path);
                }

                return AppConfigStatus.CreateFailed;
            }
        }

        private static bool IsSamePath(string first, string second)
        {
            try
            {
                return first.Length > 0
                    && string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                return false;
            }
        }

        private static byte[]? ReadEmbeddedContent()
        {
            using (Stream? resource = typeof(AppConfigFile).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (resource is null)
                {
                    return null;
                }

                using (var buffer = new MemoryStream())
                {
                    resource.CopyTo(buffer);
                    return buffer.ToArray();
                }
            }
        }

        /// <summary>Deletes the file this call created but could not finish.</summary>
        private static void DeleteIncompleteFile(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                // Nothing more can be done; the next start reports the problem again.
            }
        }

        private static bool IsFileSystemError(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is SecurityException
                || ex is NotSupportedException
                || ex is ArgumentException;
        }
    }
}
