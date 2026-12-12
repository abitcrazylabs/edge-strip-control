namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>
    /// The only places the program may open outside itself: fixed web pages in the browser and the settings folder in
    /// File Explorer.
    /// </summary>
    internal enum ShellTarget
    {
        /// <summary>The GitHub Releases page of the project.</summary>
        ReleasesPage = 0,

        /// <summary>The GitHub page of the project.</summary>
        ProjectPage = 1,

        /// <summary>The settings folder (%APPDATA%\EdgeStripControl).</summary>
        SettingsFolder = 2,
    }

    /// <summary>Opens one of the fixed <see cref="ShellTarget"/> places after the user pressed a button.</summary>
    internal interface IShellLauncher
    {
        /// <summary>Gets the full address of the project page (https://…).</summary>
        string ProjectPageUrl { get; }

        /// <summary>Opens a fixed place.</summary>
        /// <param name="target">The place.</param>
        /// <returns><see langword="true"/> if Windows accepted the request.</returns>
        bool Open(ShellTarget target);
    }
}
