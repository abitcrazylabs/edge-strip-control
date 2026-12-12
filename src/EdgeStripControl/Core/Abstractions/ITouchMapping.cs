using System.Collections.Generic;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Reads the Windows touch-to-monitor mapping records.</summary>
    internal interface ITouchMappingQuery
    {
        /// <summary>Reads the records.</summary>
        /// <returns>The value names and data; empty when there are none or they cannot be read.</returns>
        IReadOnlyList<KeyValuePair<string, string>> ReadRecords();
    }

    /// <summary>Opens the Windows touch mapping tool after the user pressed "Adjust…".</summary>
    internal interface ITouchMappingLauncher
    {
        /// <summary>Opens the tool.</summary>
        /// <returns><see langword="true"/> if Windows started it; <see langword="false"/> if it is missing or could not start.</returns>
        bool Open();
    }
}
