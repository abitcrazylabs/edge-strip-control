namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// How Windows rotates the picture on a monitor, clockwise (Windows display settings, "Display orientation").
    /// </summary>
    internal enum DisplayRotation
    {
        /// <summary>The rotation could not be read; treated as not rotated.</summary>
        Unknown = 0,

        /// <summary>Not rotated: the picture is shown as the panel is built (landscape).</summary>
        NotRotated = 1,

        /// <summary>The picture is rotated 90 degrees clockwise.</summary>
        Rotate90 = 2,

        /// <summary>The picture is rotated 180 degrees.</summary>
        Rotate180 = 3,

        /// <summary>The picture is rotated 270 degrees clockwise (90 degrees counterclockwise).</summary>
        Rotate270 = 4,
    }
}
