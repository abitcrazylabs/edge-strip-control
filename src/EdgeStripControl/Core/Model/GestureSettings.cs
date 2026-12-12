using System;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Direction of a swipe gesture, in screen orientation.
    /// </summary>
    internal enum SwipeDirection
    {
        /// <summary>Swipe down.</summary>
        Down = 0,

        /// <summary>Swipe up.</summary>
        Up = 1,

        /// <summary>Swipe left.</summary>
        Left = 2,

        /// <summary>Swipe right.</summary>
        Right = 3,
    }

    /// <summary>The "turn the screen off" swipe gesture.</summary>
    internal sealed class GestureSettings : IEquatable<GestureSettings>
    {
        /// <summary>Fewest fingers allowed (2-finger swipes would clash with scrolling and zooming).</summary>
        public const int MinFingers = 3;

        /// <summary>Most fingers allowed.</summary>
        public const int MaxFingers = 5;

        /// <summary>
        /// Default number of fingers: five, because Windows 11 uses three- and four-finger swipes in every direction
        /// when its touch gesture switch is on.
        /// </summary>
        public const int DefaultFingers = 5;

        /// <summary>Initializes a new instance of the <see cref="GestureSettings"/> class.</summary>
        /// <param name="enabled">Whether the gesture is turned on.</param>
        /// <param name="fingers">The number of fingers (3–5); other values become <see cref="DefaultFingers"/>.</param>
        /// <param name="direction">The direction; undefined values become <see cref="SwipeDirection.Down"/>.</param>
        public GestureSettings(bool enabled, int fingers, SwipeDirection direction)
        {
            Enabled = enabled;
            Fingers = IsValidFingers(fingers) ? fingers : DefaultFingers;
            Direction = IsValidDirection(direction) ? direction : SwipeDirection.Down;
        }

        /// <summary>Gets the default gesture: on, five fingers, down.</summary>
        public static GestureSettings Default { get; } = new GestureSettings(true, DefaultFingers, SwipeDirection.Down);

        /// <summary>Gets a value indicating whether the gesture is turned on.</summary>
        public bool Enabled { get; }

        /// <summary>Gets the number of fingers (3–5).</summary>
        public int Fingers { get; }

        /// <summary>Gets the swipe direction.</summary>
        public SwipeDirection Direction { get; }

        /// <summary>
        /// Gets a value indicating whether Windows 11 uses the same gesture when its "Three- and four-finger touch
        /// gestures" setting is on: three or four fingers in any direction.
        /// </summary>
        public bool ConflictsWithWindowsGestures => Fingers == 3 || Fingers == 4;

        /// <summary>Returns whether <paramref name="fingers"/> is an allowed number of fingers.</summary>
        /// <param name="fingers">The value to check.</param>
        /// <returns><see langword="true"/> if it is 3–5.</returns>
        public static bool IsValidFingers(int fingers)
        {
            return fingers >= MinFingers && fingers <= MaxFingers;
        }

        /// <summary>Returns whether <paramref name="direction"/> is a defined direction.</summary>
        /// <param name="direction">The value to check.</param>
        /// <returns><see langword="true"/> if it is defined.</returns>
        public static bool IsValidDirection(SwipeDirection direction)
        {
            return direction == SwipeDirection.Down
                || direction == SwipeDirection.Up
                || direction == SwipeDirection.Left
                || direction == SwipeDirection.Right;
        }

        /// <summary>
        /// Returns a copy that is turned on or off.
        /// </summary>
        /// <param name="value">Whether the gesture is on.</param>
        /// <returns>The new settings.</returns>
        public GestureSettings WithEnabled(bool value)
        {
            return new GestureSettings(value, Fingers, Direction);
        }

        /// <summary>
        /// Returns a copy with another number of fingers.
        /// </summary>
        /// <param name="value">The number of fingers (3–5).</param>
        /// <returns>The new settings.</returns>
        public GestureSettings WithFingers(int value)
        {
            return new GestureSettings(Enabled, value, Direction);
        }

        /// <summary>
        /// Returns a copy with another direction.
        /// </summary>
        /// <param name="value">The direction.</param>
        /// <returns>The new settings.</returns>
        public GestureSettings WithDirection(SwipeDirection value)
        {
            return new GestureSettings(Enabled, Fingers, value);
        }

        /// <inheritdoc />
        public bool Equals(GestureSettings? other)
        {
            return other is not null && Enabled == other.Enabled && Fingers == other.Fingers && Direction == other.Direction;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return Equals(obj as GestureSettings);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return (Enabled ? 1 : 0) | (Fingers << 1) | ((int)Direction << 4);
        }
    }
}
