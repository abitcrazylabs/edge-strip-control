using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Scheduling
{
    /// <summary>Compares display values so that only changed settings are written.</summary>
    internal static class DisplaySettingsDiff
    {
        /// <summary>
        /// Returns the settings whose values differ, in write order.
        /// </summary>
        /// <param name="current">The values the device holds.</param>
        /// <param name="target">The values to write.</param>
        /// <returns>The changed settings; empty when nothing changed.</returns>
        public static IReadOnlyList<DisplaySetting> Changed(DisplaySettings current, DisplaySettings target)
        {
            if (current is null)
            {
                throw new ArgumentNullException(nameof(current));
            }

            if (target is null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var changed = new List<DisplaySetting>();
            foreach (DisplaySetting setting in DisplaySettings.AllSettings)
            {
                if (current.Get(setting) != target.Get(setting))
                {
                    changed.Add(setting);
                }
            }

            return changed.AsReadOnly();
        }
    }
}
