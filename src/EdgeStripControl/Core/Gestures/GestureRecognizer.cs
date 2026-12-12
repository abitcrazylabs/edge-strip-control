using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Gestures
{
    /// <summary>
    /// How a touch sequence (from the first finger down to the last finger up) was classified.
    /// </summary>
    internal enum GestureOutcome
    {
        /// <summary>A swipe in <see cref="GestureResult.Direction"/>.</summary>
        Swipe = 0,

        /// <summary>Fewer than <see cref="GestureRecognizer.MinFingers"/> fingers at the same time.</summary>
        TooFewFingers = 1,

        /// <summary>The fingers moved less than <see cref="GestureRecognizer.MinTravel"/>.</summary>
        TooShort = 2,
    }

    /// <summary>The result of one finished touch sequence.</summary>
    internal sealed class GestureResult
    {
        /// <summary>Initializes a new instance of the <see cref="GestureResult"/> class.</summary>
        /// <param name="outcome">How the sequence was classified.</param>
        /// <param name="fingers">The highest number of fingers that touched at the same time.</param>
        /// <param name="deltaX">Horizontal movement of the fingers' center, in screen widths (positive = right).</param>
        /// <param name="deltaY">Vertical movement of the fingers' center, in screen heights (positive = down).</param>
        /// <param name="direction">The swipe direction; meaningful only when <paramref name="outcome"/> is <see cref="GestureOutcome.Swipe"/>.</param>
        /// <param name="durationMs">Time from the first finger down to the last finger up, in milliseconds.</param>
        public GestureResult(GestureOutcome outcome, int fingers, double deltaX, double deltaY, SwipeDirection direction, long durationMs)
        {
            Outcome = outcome;
            Fingers = fingers;
            DeltaX = deltaX;
            DeltaY = deltaY;
            Direction = direction;
            DurationMs = durationMs;
        }

        /// <summary>Gets how the sequence was classified.</summary>
        public GestureOutcome Outcome { get; }

        /// <summary>Gets the highest number of fingers that touched at the same time.</summary>
        public int Fingers { get; }

        /// <summary>Gets the horizontal movement of the fingers' center, in screen widths (positive = right).</summary>
        public double DeltaX { get; }

        /// <summary>Gets the vertical movement of the fingers' center, in screen heights (positive = down).</summary>
        public double DeltaY { get; }

        /// <summary>
        /// Gets the swipe direction (only meaningful for <see cref="GestureOutcome.Swipe"/>): in panel coordinates as
        /// recognized, or on the picture after <see cref="WithDirection"/>.
        /// </summary>
        public SwipeDirection Direction { get; }

        /// <summary>Gets the time from the first finger down to the last finger up, in milliseconds.</summary>
        public long DurationMs { get; }

        /// <summary>Returns a copy with another direction, for the direction on a rotated picture.</summary>
        /// <param name="direction">The direction on the picture.</param>
        /// <returns>The new result.</returns>
        public GestureResult WithDirection(SwipeDirection direction)
        {
            return new GestureResult(Outcome, Fingers, DeltaX, DeltaY, direction, DurationMs);
        }

        /// <summary>
        /// Returns whether this result is the configured gesture: a swipe with exactly the configured number of
        /// fingers in the configured direction, while the gesture is turned on.
        /// </summary>
        /// <param name="settings">The gesture settings.</param>
        /// <returns><see langword="true"/> if the result matches.</returns>
        public bool Matches(GestureSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return settings.Enabled && Outcome == GestureOutcome.Swipe && Fingers == settings.Fingers && Direction == settings.Direction;
        }
    }

    /// <summary>Turns touch contacts into swipe gestures.</summary>
    internal sealed class GestureRecognizer
    {
        /// <summary>Fewest fingers that can form a gesture.</summary>
        public const int MinFingers = 2;

        /// <summary>
        /// Smallest movement along the main axis, in panel heights (the short side; about 1.5 cm on the XENEON EDGE),
        /// the same physical distance on both axes.
        /// </summary>
        public const double MinTravel = 0.15;

        /// <summary>Width divided by height of the XENEON EDGE panel (2560 × 720, square pixels).</summary>
        public const double PanelAspect = 2560.0 / 720.0;

        /// <summary>A contact without an update for this long is dropped.</summary>
        public const long ContactStaleMs = 1500;

        private readonly Dictionary<int, TrackedContact> _contacts = new Dictionary<int, TrackedContact>();
        private readonly List<int> _staleIds = new List<int>();
        private int _peak;
        private long _startTime;
        private double _startX;
        private double _startY;
        private double _endX;
        private double _endY;

        /// <summary>Gets the number of fingers currently touching.</summary>
        public int ActiveContacts => _contacts.Count;

        /// <summary>Processes the contacts of one touch report.</summary>
        /// <param name="nowMs">A monotonic time in milliseconds.</param>
        /// <param name="contacts">The contacts in the report (may be only part of the fingers).</param>
        /// <returns>The result when the last finger lifted; otherwise <see langword="null"/>.</returns>
        public GestureResult? Update(long nowMs, IReadOnlyList<TouchContact> contacts)
        {
            if (contacts is null)
            {
                throw new ArgumentNullException(nameof(contacts));
            }

            RemoveStale(nowMs);

            for (int i = 0; i < contacts.Count; i++)
            {
                TouchContact contact = contacts[i];
                if (contact.Touching)
                {
                    _contacts[contact.Id] = new TrackedContact(Clamp(contact.X), Clamp(contact.Y), nowMs);
                }
                else
                {
                    _contacts.Remove(contact.Id);
                }
            }

            int active = _contacts.Count;
            if (active > _peak)
            {
                if (_peak == 0)
                {
                    _startTime = nowMs;
                }

                _peak = active;
                Center(out _startX, out _startY);
                _endX = _startX;
                _endY = _startY;
            }
            else if (active > 0 && active == _peak)
            {
                Center(out _endX, out _endY);
            }

            if (active == 0 && _peak > 0)
            {
                GestureResult result = Finish(nowMs);
                _peak = 0;
                return result;
            }

            return null;
        }

        /// <summary>
        /// Forgets all contacts and any sequence in progress.
        /// </summary>
        public void Reset()
        {
            _contacts.Clear();
            _peak = 0;
        }

        private static double Clamp(double value)
        {
            return value < 0 ? 0 : value > 1 ? 1 : value;
        }

        private void RemoveStale(long nowMs)
        {
            if (_contacts.Count == 0)
            {
                return;
            }

            _staleIds.Clear();
            foreach (KeyValuePair<int, TrackedContact> pair in _contacts)
            {
                if (nowMs - pair.Value.LastSeen > ContactStaleMs)
                {
                    _staleIds.Add(pair.Key);
                }
            }

            foreach (int id in _staleIds)
            {
                _contacts.Remove(id);
            }

            if (_staleIds.Count > 0 && _contacts.Count == 0)
            {
                // The lift was never reported: cancel instead of guessing a result.
                _peak = 0;
            }
        }

        private void Center(out double x, out double y)
        {
            double sumX = 0;
            double sumY = 0;
            foreach (TrackedContact contact in _contacts.Values)
            {
                sumX += contact.X;
                sumY += contact.Y;
            }

            x = sumX / _contacts.Count;
            y = sumY / _contacts.Count;
        }

        private GestureResult Finish(long nowMs)
        {
            double dx = _endX - _startX;
            double dy = _endY - _startY;
            long duration = nowMs - _startTime;
            if (_peak < MinFingers)
            {
                return new GestureResult(GestureOutcome.TooFewFingers, _peak, dx, dy, SwipeDirection.Down, duration);
            }

            // Compare real distances: horizontal movement in panel heights.
            double absX = Math.Abs(dx) * PanelAspect;
            double absY = Math.Abs(dy);
            if (Math.Max(absX, absY) < MinTravel)
            {
                return new GestureResult(GestureOutcome.TooShort, _peak, dx, dy, SwipeDirection.Down, duration);
            }

            SwipeDirection direction = absX > absY
                ? (dx > 0 ? SwipeDirection.Right : SwipeDirection.Left)
                : (dy > 0 ? SwipeDirection.Down : SwipeDirection.Up);
            return new GestureResult(GestureOutcome.Swipe, _peak, dx, dy, direction, duration);
        }

        private readonly struct TrackedContact
        {
            public TrackedContact(double x, double y, long lastSeen)
            {
                X = x;
                Y = y;
                LastSeen = lastSeen;
            }

            public double X { get; }

            public double Y { get; }

            public long LastSeen { get; }
        }
    }
}
