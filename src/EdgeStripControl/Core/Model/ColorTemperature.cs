using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Converts between an approximate color temperature and the red, green, and blue gains.
    /// </summary>
    internal static class ColorTemperature
    {
        /// <summary>The warmest temperature offered, in kelvins.</summary>
        public const int Minimum = 2700;

        /// <summary>The coolest temperature offered, in kelvins.</summary>
        public const int Maximum = 10000;

        /// <summary>The distance between two temperatures, in kelvins.</summary>
        public const int Step = 50;

        /// <summary>The temperature assumed for the factory gains, in kelvins.</summary>
        public const int Reference = 6500;

        // The gains are assumed to scale the video signal, so the light follows them with the display gamma.
        // Use 1.0 if the light turns out to be proportional to the gains.
        private const double GainExponent = 2.2;

        // Factory gains; no gain is raised above them.
        private const byte ReferenceRed = 151;
        private const byte ReferenceGreen = 127;
        private const byte ReferenceBlue = 139;

        // Largest difference (natural logarithm of gain ratios) still shown as a color temperature.
        private const double MaximumDeviation = 0.12;

        private static readonly double[] ReferenceLight = LinearRgb(Reference);

        /// <summary>Gets the marked temperatures, warmest first.</summary>
        public static IReadOnlyList<int> Marks { get; } = Array.AsReadOnly(new[] { Minimum, 4000, 5000, Reference, Maximum });

        /// <summary>Returns the settings with the gains of a color temperature.</summary>
        /// <param name="settings">The settings to change.</param>
        /// <param name="kelvin">The temperature, limited to the offered range.</param>
        /// <returns>The settings with new red, green, and blue gains.</returns>
        public static DisplaySettings Apply(DisplaySettings settings, int kelvin)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            double[] ratios = GainRatios(Math.Max(Minimum, Math.Min(Maximum, kelvin)));
            double highest = Math.Max(ratios[0], Math.Max(ratios[1], ratios[2]));
            return settings
                .With(DisplaySetting.Red, Gain(ReferenceRed, ratios[0] / highest))
                .With(DisplaySetting.Green, Gain(ReferenceGreen, ratios[1] / highest))
                .With(DisplaySetting.Blue, Gain(ReferenceBlue, ratios[2] / highest));
        }

        /// <summary>Returns the color temperature closest to the gains.</summary>
        /// <param name="settings">The settings.</param>
        /// <param name="kelvin">The closest temperature.</param>
        /// <returns><see langword="false"/> if the gains are too far from every offered temperature.</returns>
        public static bool TryEstimate(DisplaySettings settings, out int kelvin)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            // Several temperatures can round to the same gains; the marked ones win.
            foreach (int mark in Marks)
            {
                if (Apply(settings, mark).Equals(settings))
                {
                    kelvin = mark;
                    return true;
                }
            }

            double red = RelativeGain(settings.Red, ReferenceRed);
            double green = RelativeGain(settings.Green, ReferenceGreen);
            double blue = RelativeGain(settings.Blue, ReferenceBlue);
            double smallest = double.MaxValue;
            kelvin = Reference;
            for (int candidate = Minimum; candidate <= Maximum; candidate += Step)
            {
                double[] ratios = GainRatios(candidate);
                double warm = red - green - Math.Log(ratios[0] / ratios[1]);
                double cool = blue - green - Math.Log(ratios[2] / ratios[1]);
                double deviation = Math.Sqrt((warm * warm) + (cool * cool));
                if (deviation < smallest)
                {
                    smallest = deviation;
                    kelvin = candidate;
                }
            }

            return smallest <= MaximumDeviation;
        }

        /// <summary>Returns where a temperature lies between the warmest (0) and the coolest (1).</summary>
        /// <param name="kelvin">The temperature.</param>
        /// <returns>The position, evenly spaced to the eye.</returns>
        public static double ToPosition(int kelvin)
        {
            // Equal steps in reciprocal temperature look about equally large.
            return ((1.0 / Minimum) - (1.0 / kelvin)) / ((1.0 / Minimum) - (1.0 / Maximum));
        }

        /// <summary>Returns the temperature at a position, rounded to <see cref="Step"/>.</summary>
        /// <param name="position">The position, 0 (warmest) to 1 (coolest).</param>
        /// <returns>The temperature.</returns>
        public static int FromPosition(double position)
        {
            double limited = Math.Max(0.0, Math.Min(1.0, position));
            double kelvin = 1.0 / ((1.0 / Minimum) - (limited * ((1.0 / Minimum) - (1.0 / Maximum))));
            return (int)Math.Round(kelvin / Step) * Step;
        }

        private static double[] GainRatios(int kelvin)
        {
            double[] light = LinearRgb(kelvin);
            var ratios = new double[light.Length];
            for (int i = 0; i < light.Length; i++)
            {
                ratios[i] = Math.Pow(light[i] / ReferenceLight[i], 1.0 / GainExponent);
            }

            return ratios;
        }

        private static double[] LinearRgb(double kelvin)
        {
            // Chromaticity of a black body (cubic approximation by Kim et al.).
            double t = 1000.0 / kelvin;
            double x;
            double y;
            if (kelvin < 4000)
            {
                x = (-0.2661239 * t * t * t) - (0.2343589 * t * t) + (0.8776956 * t) + 0.179910;
                y = (-0.9549476 * x * x * x) - (1.37418593 * x * x) + (2.09137015 * x) - 0.16748867;
            }
            else
            {
                x = (-3.0258469 * t * t * t) + (2.1070379 * t * t) + (0.2226347 * t) + 0.240390;
                y = (3.0817580 * x * x * x) - (5.87338670 * x * x) + (3.75112997 * x) - 0.37001483;
            }

            // CIE XYZ at Y = 1 to linear sRGB.
            double bigX = x / y;
            double bigZ = (1.0 - x - y) / y;
            return new[]
            {
                (3.2406 * bigX) - 1.5372 - (0.4986 * bigZ),
                (-0.9689 * bigX) + 1.8758 + (0.0415 * bigZ),
                (0.0557 * bigX) - 0.2040 + (1.0570 * bigZ),
            };
        }

        private static byte Gain(byte reference, double ratio)
        {
            return (byte)Math.Round(reference * ratio);
        }

        private static double RelativeGain(byte gain, byte reference)
        {
            return Math.Log(Math.Max((byte)1, gain) / (double)reference);
        }
    }
}
