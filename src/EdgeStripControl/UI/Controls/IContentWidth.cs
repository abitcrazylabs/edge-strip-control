namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// A control or container that reports the smallest width at which all of its texts fit on one line, without "…".
    /// </summary>
    internal interface IContentWidth
    {
        /// <summary>
        /// Returns the smallest width, in pixels on the current monitor, at which every text fits.
        /// </summary>
        /// <returns>The width in pixels, or 0 if there is no such limit.</returns>
        int MinimumContentWidth();
    }
}
