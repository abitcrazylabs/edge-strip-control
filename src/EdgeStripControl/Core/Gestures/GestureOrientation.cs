using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Gestures
{
    /// <summary>
    /// Converts swipe directions measured on the touch panel to directions on the picture that Windows shows.
    /// </summary>
    internal static class GestureOrientation
    {
        /// <summary>Returns the direction on the picture for a swipe measured on the panel.</summary>
        /// <param name="panelDirection">The direction in panel coordinates.</param>
        /// <param name="rotation">How Windows rotates the picture; <see cref="DisplayRotation.Unknown"/> counts as not rotated.</param>
        /// <returns>The direction on the picture.</returns>
        public static SwipeDirection ToScreen(SwipeDirection panelDirection, DisplayRotation rotation)
        {
            int quarterTurns = rotation switch
            {
                DisplayRotation.Rotate90 => 1,
                DisplayRotation.Rotate180 => 2,
                DisplayRotation.Rotate270 => 3,
                _ => 0,
            };

            // Turning clockwise by one quarter moves one step forward in the clockwise order.
            int index = (ClockwiseIndex(panelDirection) + quarterTurns) % 4;
            return FromClockwiseIndex(index);
        }

        /// <summary>
        /// Returns the position of a direction in the clockwise order up, right, down, left.
        /// </summary>
        private static int ClockwiseIndex(SwipeDirection direction)
        {
            return direction switch
            {
                SwipeDirection.Up => 0,
                SwipeDirection.Right => 1,
                SwipeDirection.Down => 2,
                _ => 3,
            };
        }

        private static SwipeDirection FromClockwiseIndex(int index)
        {
            return index switch
            {
                0 => SwipeDirection.Up,
                1 => SwipeDirection.Right,
                2 => SwipeDirection.Down,
                _ => SwipeDirection.Left,
            };
        }
    }
}
