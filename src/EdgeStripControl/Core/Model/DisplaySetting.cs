namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// One of the six display picture values that can be written to the device.
    /// </summary>
    internal enum DisplaySetting
    {
        /// <summary>Brightness, 0–100.</summary>
        Brightness = 0,

        /// <summary>Contrast, 0–100.</summary>
        Contrast = 1,

        /// <summary>Backlight, 0–100.</summary>
        Backlight = 2,

        /// <summary>Red gain, 0–255.</summary>
        Red = 3,

        /// <summary>Green gain, 0–255.</summary>
        Green = 4,

        /// <summary>Blue gain, 0–255.</summary>
        Blue = 5,
    }
}
