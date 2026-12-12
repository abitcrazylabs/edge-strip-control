using System;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Describes how the settings were obtained at startup.
    /// </summary>
    internal enum SettingsLoadStatus
    {
        /// <summary>
        /// The settings file was read successfully.
        /// </summary>
        Loaded = 0,

        /// <summary>
        /// No settings file existed; default settings were created.
        /// </summary>
        CreatedDefaults = 1,

        /// <summary>The settings file could not be parsed.</summary>
        RecoveredFromCorruptFile = 2,

        /// <summary>The settings file was written by a newer version.</summary>
        NewerVersion = 3,

        /// <summary>The settings folder could not be read or written.</summary>
        Unavailable = 4,
    }

    /// <summary>
    /// Result of loading the settings at startup.
    /// </summary>
    internal sealed class SettingsLoadResult
    {
        /// <summary>Initializes a new instance of the <see cref="SettingsLoadResult"/> class.</summary>
        /// <param name="settings">The settings to use.</param>
        /// <param name="status">How the settings were obtained.</param>
        public SettingsLoadResult(AppSettings settings, SettingsLoadStatus status)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Status = status;
        }

        /// <summary>
        /// Gets the settings to use.
        /// </summary>
        public AppSettings Settings { get; }

        /// <summary>
        /// Gets how the settings were obtained.
        /// </summary>
        public SettingsLoadStatus Status { get; }
    }
}
