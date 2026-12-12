using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Pairing
{
    /// <summary>Whether Windows maps the touch screen of a unit to the unit's own monitor.</summary>
    internal enum TouchMappingState
    {
        /// <summary>Not checked, or the touch screen or the monitor of the unit is not known.</summary>
        Unknown = 0,

        /// <summary>Windows has no mapping record for the touch screen and maps touch by itself.</summary>
        NoRecord = 1,

        /// <summary>The record points to the unit's monitor.</summary>
        Correct = 2,

        /// <summary>The record points to another monitor: the main window shows a notice with "Adjust…".</summary>
        OtherMonitor = 3,
    }

    /// <summary>Compares the Windows touch mapping records with a unit's touch screen and monitor.</summary>
    internal static class TouchMappingCheck
    {
        /// <summary>Returns the touch screen path of a record's value name: the part after the first '-'.</summary>
        /// <param name="valueName">The value name, for example "20-\\?\HID#VID_27C0&amp;PID_0859…".</param>
        /// <returns>The path, or <see langword="null"/> if the name has no '-' or nothing after it.</returns>
        public static string? TouchPathOf(string? valueName)
        {
            if (valueName is null || valueName.Length == 0)
            {
                return null;
            }

            int dash = valueName.IndexOf('-');
            return dash < 0 || dash == valueName.Length - 1 ? null : valueName.Substring(dash + 1);
        }

        /// <summary>Decides whether the touch screen is mapped to the monitor.</summary>
        /// <param name="records">The records: value name and data.</param>
        /// <param name="touchPath">The device interface path of the unit's touch screen, or <see langword="null"/>.</param>
        /// <param name="monitorPath">The device interface path of the unit's monitor, or <see langword="null"/>.</param>
        /// <returns>The state; <see cref="TouchMappingState.Unknown"/> when either path is missing.</returns>
        public static TouchMappingState Decide(IReadOnlyList<KeyValuePair<string, string>> records, string? touchPath, string? monitorPath)
        {
            if (records is null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (string.IsNullOrEmpty(touchPath) || string.IsNullOrEmpty(monitorPath))
            {
                return TouchMappingState.Unknown;
            }

            foreach (KeyValuePair<string, string> record in records)
            {
                if (string.Equals(TouchPathOf(record.Key), touchPath, StringComparison.OrdinalIgnoreCase))
                {
                    string target = record.Value is null ? string.Empty : record.Value.Trim();
                    return string.Equals(target, monitorPath, StringComparison.OrdinalIgnoreCase)
                        ? TouchMappingState.Correct
                        : TouchMappingState.OtherMonitor;
                }
            }

            return TouchMappingState.NoRecord;
        }
    }
}
