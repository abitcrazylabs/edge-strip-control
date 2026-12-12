namespace EdgeStripControl.Core.Gestures
{
    /// <summary>One contact (finger) read from a touch screen report.</summary>
    internal readonly struct TouchContact
    {
        /// <summary>Initializes a new instance of the <see cref="TouchContact"/> struct.</summary>
        /// <param name="id">The contact identifier reported by the touch screen.</param>
        /// <param name="touching">Whether the finger touches the screen (HID tip switch).</param>
        /// <param name="x">The horizontal position, 0–1.</param>
        /// <param name="y">The vertical position, 0–1.</param>
        public TouchContact(int id, bool touching, double x, double y)
        {
            Id = id;
            Touching = touching;
            X = x;
            Y = y;
        }

        /// <summary>Gets the contact identifier reported by the touch screen.</summary>
        public int Id { get; }

        /// <summary>Gets a value indicating whether the finger touches the screen.</summary>
        public bool Touching { get; }

        /// <summary>Gets the horizontal position, 0 (left) to 1 (right).</summary>
        public double X { get; }

        /// <summary>Gets the vertical position, 0 (top) to 1 (bottom).</summary>
        public double Y { get; }
    }
}
