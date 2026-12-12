using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>One slider row: label, track with thumb, and the value as a number.</summary>
    internal sealed class SliderRow : ThemedControl, IContentWidth
    {
        private const int RowHeight = 26;
        private const int LabelWidth = 78;
        private const int ValueWidth = 26;
        private const int Gap = 8;
        private const int TrackHeight = 4;
        private const int ThumbSize = 14;
        private const int MinimumTrack = 60;

        private string _label = string.Empty;
        private int _maximum = 100;
        private int _value;
        private bool _dragging;
        private int _labelColumn;
        private int _valueColumn;

        /// <summary>Initializes a new instance of the <see cref="SliderRow"/> class.</summary>
        public SliderRow()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        /// <summary>
        /// Raised when the user changes the value (not when it is set by code).
        /// </summary>
        public event EventHandler? UserValueChanged;

        /// <summary>Gets or sets the label text.</summary>
        public string Label
        {
            get => _label;
            set
            {
                _label = value ?? string.Empty;
                AccessibleName = _label;
                Invalidate();
            }
        }

        /// <summary>Gets or sets the highest value (the lowest is 0).</summary>
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(1, value);
                _value = Math.Min(_value, _maximum);
                Invalidate();
            }
        }

        /// <summary>Gets or sets the value.</summary>
        public int Value
        {
            get => _value;
            set
            {
                int v = Math.Max(0, Math.Min(_maximum, value));
                if (v != _value)
                {
                    _value = v;
                    Invalidate();
                    AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                }
            }
        }

        /// <summary>Gets or sets the fill color, or <see cref="Color.Empty"/> for the accent color.</summary>
        public Color FillColor { get; set; } = Color.Empty;

        /// <summary>Gets a value indicating whether the user is dragging the thumb.</summary>
        public bool IsDragging => _dragging;

        /// <summary>Gets or sets the width of the label column in pixels.</summary>
        public int LabelColumnWidth
        {
            get => Math.Max(Px(LabelWidth), _labelColumn);
            set
            {
                int width = Math.Max(0, value);
                if (width != _labelColumn)
                {
                    _labelColumn = width;
                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Measures the width the label needs, in pixels.
        /// </summary>
        /// <returns>The width.</returns>
        public int MeasureLabel()
        {
            return MeasurePaddedLine(_label, Font);
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            _valueColumn = MeasureValueColumn();
            return LabelColumnWidth + _valueColumn + Px((Gap * 2) + MinimumTrack);
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new SliderAccessibleObject(this);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            // Measured here (font, text size, or monitor changed) rather than on every paint or mouse move.
            _valueColumn = MeasureValueColumn();
        }

        /// <inheritdoc />
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                case Keys.PageUp:
                case Keys.PageDown:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled)
            {
                return;
            }

            int? next = e.KeyCode switch
            {
                Keys.Left or Keys.Down => _value - 1,
                Keys.Right or Keys.Up => _value + 1,
                Keys.PageDown => _value - 10,
                Keys.PageUp => _value + 10,
                Keys.Home => 0,
                Keys.End => _maximum,
                _ => null,
            };

            if (next.HasValue)
            {
                SetByUser(next.Value);
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }

            GetTrack(out float left, out float right, out _);
            float radius = PxF(ThumbSize) / 2f;
            if (e.X < left - radius || e.X > right + radius)
            {
                return;
            }

            Focus();
            _dragging = true;
            Capture = true;
            SetByUser(ValueAt(e.X));
        }

        /// <inheritdoc />
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                SetByUser(ValueAt(e.X));
            }
        }

        /// <inheritdoc />
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
            }
        }

        /// <inheritdoc />
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            _dragging = false;
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            Color surface = Surface;
            Color text = Enabled ? p.SubtleText : ThemePalette.Blend(p.SubtleText, surface, 0.5f);
            int height = Height;

            var labelRect = new Rectangle(0, 0, LabelColumnWidth, height);
            TextRenderer.DrawText(g, _label, Font, labelRect, text, surface, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int valueColumn = ValueColumnWidth();
            var valueRect = new Rectangle(Width - valueColumn, 0, valueColumn, height);
            Color valueColor = Enabled ? p.Text : ThemePalette.Blend(p.Text, surface, 0.5f);
            TextRenderer.DrawText(g, _value.ToString(CultureInfo.CurrentCulture), Font, valueRect, valueColor, surface, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            GetTrack(out float left, out float right, out float centerY);
            float trackHeight = PxF(TrackHeight);
            float thumb = PxF(ThumbSize);
            float radius = thumb / 2f;
            float thumbX = left + ((right - left) * _value / _maximum);

            Color track = Enabled ? p.Track : ThemePalette.Blend(p.Track, surface, 0.6f);
            Color fill = FillColor.IsEmpty ? p.Accent : FillColor;
            if (!Enabled)
            {
                fill = ThemePalette.Blend(fill, surface, 0.4f);
            }

            var trackRect = new RectangleF(left - radius, centerY - (trackHeight / 2f), (right - left) + thumb, trackHeight);
            Drawing.FillRounded(g, UiTheme.Brush(track), trackRect, trackHeight / 2f);
            var fillRect = new RectangleF(trackRect.Left, trackRect.Top, (thumbX - trackRect.Left) + 0.5f, trackHeight);
            Drawing.FillRounded(g, UiTheme.Brush(fill), fillRect, trackHeight / 2f);

            var thumbRect = new RectangleF(thumbX - radius, centerY - radius, thumb, thumb);
            g.FillEllipse(UiTheme.Brush(Enabled ? p.Thumb : ThemePalette.Blend(p.Thumb, surface, 0.6f)), thumbRect);
            g.DrawEllipse(UiTheme.Pen(p.ThumbBorder, 1f), thumbRect);

            var focusRect = RectangleF.Inflate(thumbRect, PxF(2.5f), PxF(2.5f));
            DrawFocus(g, focusRect, (ThumbSize / 2f) + 2.5f);
        }

        private void GetTrack(out float left, out float right, out float centerY)
        {
            float radius = PxF(ThumbSize) / 2f;
            left = LabelColumnWidth + Px(Gap) + radius;
            right = Width - ValueColumnWidth() - Px(Gap) - radius;
            if (right < left)
            {
                right = left;
            }

            centerY = Height / 2f;
        }

        private int ValueColumnWidth()
        {
            return _valueColumn > 0 ? _valueColumn : Px(ValueWidth);
        }

        private int MeasureValueColumn()
        {
            // Wide enough for the largest value in the current font.
            return Math.Max(Px(ValueWidth), MeasurePaddedLine(_maximum.ToString(CultureInfo.CurrentCulture), Font));
        }

        private int ValueAt(int x)
        {
            GetTrack(out float left, out float right, out _);
            if (right <= left)
            {
                return _value;
            }

            float fraction = (x - left) / (right - left);
            return (int)Math.Round(Math.Max(0f, Math.Min(1f, fraction)) * _maximum);
        }

        private void SetByUser(int value)
        {
            int before = _value;
            Value = value;
            if (_value != before)
            {
                UserValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Reports the slider to screen readers with its label as the name and its number as the value.
        /// </summary>
        private sealed class SliderAccessibleObject : ControlAccessibleObject
        {
            private readonly SliderRow _owner;

            public SliderAccessibleObject(SliderRow owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override AccessibleRole Role => AccessibleRole.Slider;

            public override string Name
            {
                get => _owner.Label;
                set
                {
                }
            }

            public override string Value
            {
                get => _owner.Value.ToString(CultureInfo.CurrentCulture);
                set
                {
                }
            }
        }
    }
}
