namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Defines when display changes are written to the device.
    /// </summary>
    internal enum ApplyMode
    {
        /// <summary>
        /// Changes are written automatically after the user stops adjusting (debounced).
        /// </summary>
        Auto = 0,

        /// <summary>
        /// Changes are written only when the user presses Apply.
        /// </summary>
        Manual = 1,
    }
}
