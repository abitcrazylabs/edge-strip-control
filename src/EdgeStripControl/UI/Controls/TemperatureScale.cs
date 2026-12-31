using System;
using System.Collections.Generic;
using System.Globalization;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// Maps the steps of a slider to color temperatures: step 0 is the warmest, each step is 50 K.
    /// </summary>
    internal sealed class TemperatureScale : ISliderScale
    {
        // How close to a mark (part of the track) a dragged thumb snaps to it.
        private const double SnapDistance = 0.015;

        /// <inheritdoc />
        public int Maximum => ToStep(ColorTemperature.Maximum);

        /// <inheritdoc />
        public IReadOnlyList<int> Marks { get; } = Array.ConvertAll(ToArray(ColorTemperature.Marks), ToStep);

        /// <summary>Returns the slider step of a temperature.</summary>
        /// <param name="kelvin">The temperature.</param>
        /// <returns>The step.</returns>
        public static int ToStep(int kelvin)
        {
            return (kelvin - ColorTemperature.Minimum) / ColorTemperature.Step;
        }

        /// <summary>Returns the temperature of a slider step.</summary>
        /// <param name="step">The step.</param>
        /// <returns>The temperature in kelvins.</returns>
        public static int ToKelvin(int step)
        {
            return ColorTemperature.Minimum + (step * ColorTemperature.Step);
        }

        /// <inheritdoc />
        public double ToPosition(int value)
        {
            return ColorTemperature.ToPosition(ToKelvin(value));
        }

        /// <inheritdoc />
        public int FromPosition(double position)
        {
            foreach (int mark in Marks)
            {
                if (Math.Abs(ToPosition(mark) - position) <= SnapDistance)
                {
                    return mark;
                }
            }

            return ToStep(ColorTemperature.FromPosition(position));
        }

        /// <inheritdoc />
        public string Format(int value)
        {
            return ToKelvin(value).ToString(CultureInfo.CurrentCulture) + "K";
        }

        private static int[] ToArray(IReadOnlyList<int> values)
        {
            var array = new int[values.Count];
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = values[i];
            }

            return array;
        }
    }
}
