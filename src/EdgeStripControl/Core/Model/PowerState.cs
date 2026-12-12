namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Screen power state of one XENEON EDGE, as read back through DDC/CI (VCP 0xD6).
    /// </summary>
    internal enum PowerState
    {
        /// <summary>Not read yet (the device is connecting, or the first read is in progress).</summary>
        Unknown = 0,

        /// <summary>The screen is on.</summary>
        On = 1,

        /// <summary>The screen is off (standby, suspend, soft off, or hard off).</summary>
        Off = 2,

        /// <summary>
        /// Power control is not available: the monitor is active but did not answer DDC/CI or gave a value that
        /// cannot be trusted (for example DDC/CI is turned off in the on-screen menu).
        /// </summary>
        Unavailable = 3,

        /// <summary>
        /// More than one XENEON EDGE monitor is active and the controlled unit's monitor could not be identified.
        /// </summary>
        NotPaired = 4,

        /// <summary>
        /// No XENEON EDGE monitor is among the active displays: no picture signal (the display cable is not
        /// connected) or the display is turned off in Windows.
        /// </summary>
        NoDisplay = 5,
    }

    /// <summary>
    /// Why the last screen power change failed.
    /// </summary>
    internal enum PowerFailure
    {
        /// <summary>No failure.</summary>
        None = 0,

        /// <summary>The value was written but the read-back did not confirm it, or the write was not accepted.</summary>
        NotConfirmed = 1,

        /// <summary>The monitor could not be reached through DDC/CI.</summary>
        Unavailable = 2,

        /// <summary>The request failed the allow-list or deny-list check and was not sent.</summary>
        Rejected = 3,
    }
}
