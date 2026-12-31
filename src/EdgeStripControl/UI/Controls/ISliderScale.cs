using System.Collections.Generic;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// Describes a slider whose values are not spaced evenly or are not shown as plain numbers.
    /// </summary>
    internal interface ISliderScale
    {
        /// <summary>Gets the highest slider value (the lowest is 0).</summary>
        int Maximum { get; }

        /// <summary>Gets the values marked with a dot on the track.</summary>
        IReadOnlyList<int> Marks { get; }

        /// <summary>Returns where a value lies on the track.</summary>
        /// <param name="value">The slider value.</param>
        /// <returns>The position, 0 (left) to 1 (right).</returns>
        double ToPosition(int value);

        /// <summary>Returns the value at a position on the track.</summary>
        /// <param name="position">The position, 0 (left) to 1 (right).</param>
        /// <returns>The slider value.</returns>
        int FromPosition(double position);

        /// <summary>Returns the text shown for a value.</summary>
        /// <param name="value">The slider value.</param>
        /// <returns>The text.</returns>
        string Format(int value);
    }
}
