namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Checks whether Corsair iCUE is running (reads the process list only; never changes iCUE).</summary>
    internal interface IIcueDetector
    {
        /// <summary>Returns whether an iCUE process is running.</summary>
        /// <returns><see langword="true"/> if iCUE is running; <see langword="false"/> otherwise or if unknown.</returns>
        bool IsRunning();
    }
}
