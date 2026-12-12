namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// What happened to the application configuration file (EdgeStripControl.exe.config) at startup.
    /// </summary>
    internal enum AppConfigStatus
    {
        /// <summary>The file was already next to the executable; nothing was written.</summary>
        Present,

        /// <summary>The file was missing and has been created; it takes effect from the next start.</summary>
        Created,

        /// <summary>The file was missing and could not be created (for example, a read-only folder).</summary>
        CreateFailed,

        /// <summary>
        /// The runtime reads a configuration file other than the one next to the executable; nothing was checked or
        /// written.
        /// </summary>
        NotChecked,
    }
}
