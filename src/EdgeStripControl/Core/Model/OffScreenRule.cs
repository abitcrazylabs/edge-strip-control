using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Decides where a window goes when it would be on a monitor that is turned off.
    /// </summary>
    internal static class OffScreenRule
    {
        /// <summary>Returns the monitor a window should move to.</summary>
        /// <param name="current">The monitor with the window's top edge.</param>
        /// <param name="turnedOff">The monitor that is turned off, or <see langword="null"/>.</param>
        /// <param name="primary">The primary monitor.</param>
        /// <param name="all">All active monitors.</param>
        /// <returns>The monitor to move to, or <see langword="null"/> if the window can stay or has nowhere to go.</returns>
        public static string? MoveTo(string current, string? turnedOff, string primary, IReadOnlyList<string> all)
        {
            return turnedOff is not null && Same(current, turnedOff) ? Visible(turnedOff, primary, all) : null;
        }

        /// <summary>Returns the primary monitor, or another one if the primary monitor is turned off.</summary>
        /// <param name="turnedOff">The monitor that is turned off, or <see langword="null"/>.</param>
        /// <param name="primary">The primary monitor.</param>
        /// <param name="all">All active monitors.</param>
        /// <returns>The monitor, or <see langword="null"/> if every monitor is turned off.</returns>
        public static string? Visible(string? turnedOff, string primary, IReadOnlyList<string> all)
        {
            if (all is null)
            {
                throw new ArgumentNullException(nameof(all));
            }

            if (turnedOff is null || !Same(primary, turnedOff))
            {
                return primary;
            }

            foreach (string monitor in all)
            {
                if (!Same(monitor, turnedOff))
                {
                    return monitor;
                }
            }

            return null;
        }

        private static bool Same(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }
}
