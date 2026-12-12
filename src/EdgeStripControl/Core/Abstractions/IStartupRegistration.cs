namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>What Windows will do with the program at sign-in, as read from the registry.</summary>
    internal enum StartupState
    {
        /// <summary>The program is not registered to start with Windows.</summary>
        Off = 0,

        /// <summary>Registered for this executable and not turned off in Windows: it starts at sign-in.</summary>
        On = 1,

        /// <summary>Registered for another location (the program was moved): it does not start from here.</summary>
        OtherLocation = 2,

        /// <summary>Registered for this executable, but turned off in the Windows Startup apps list.</summary>
        DisabledByWindows = 3,

        /// <summary>The registry could not be read.</summary>
        Unknown = 4,
    }

    /// <summary>
    /// Starts the program with Windows through its own value under
    /// HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
    /// </summary>
    internal interface IStartupRegistration
    {
        /// <summary>Reads the registration and whether Windows turned it off.</summary>
        /// <returns>The current state.</returns>
        StartupState Read();

        /// <summary>
        /// Writes (for the current executable) or deletes the program's Run value; when turning it on, also deletes
        /// the program's own StartupApproved value if Windows has it turned off.
        /// </summary>
        /// <param name="enabled"><see langword="true"/> to start with Windows; <see langword="false"/> to stop.</param>
        /// <returns><see langword="true"/> if the registry was changed as requested.</returns>
        bool SetEnabled(bool enabled);
    }
}
