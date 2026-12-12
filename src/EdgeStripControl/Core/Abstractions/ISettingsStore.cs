using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// Loads and saves the application settings.
    /// </summary>
    internal interface ISettingsStore
    {
        /// <summary>Loads the settings.</summary>
        /// <returns>The settings to use and how they were obtained.</returns>
        SettingsLoadResult LoadOrCreate();

        /// <summary>Saves the settings atomically (write to a temporary file, then replace).</summary>
        /// <param name="settings">The settings to save.</param>
        /// <returns><see langword="true"/> if the settings were saved; otherwise <see langword="false"/>.</returns>
        bool TrySave(AppSettings settings);
    }
}
