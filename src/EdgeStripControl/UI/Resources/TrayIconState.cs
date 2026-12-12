namespace EdgeStripControl.UI.Resources
{
    /// <summary>The state shown by the tray icon.</summary>
    internal enum TrayIconState
    {
        /// <summary>The device is connected and its screen is on (filled strip with "EDGE").</summary>
        Connected = 0,

        /// <summary>The device is connected and its screen is off (outline).</summary>
        ScreenOff = 1,

        /// <summary>Connecting to the device (dashed outline).</summary>
        Connecting = 2,

        /// <summary>No device is connected (outline with a slash).</summary>
        NotFound = 3,

        /// <summary>The device reported an error (filled strip with a red dot).</summary>
        Error = 4,

        /// <summary>The device is connected but its screen has no picture signal.</summary>
        NoDisplay = 5,
    }
}
