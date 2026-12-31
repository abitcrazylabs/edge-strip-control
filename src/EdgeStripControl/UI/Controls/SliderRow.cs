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
        private int _sharedValueColumn;
        private ISliderScale? _scale;
        private bool _hasValue = true;
        private string _description = string.Empty;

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

        /// <summary>
        /// Gets or sets the scale, or <see langword="null"/> for evenly spaced plain numbers.
        /// </summary>
        public ISliderScale? ValueScale
        {
            get => _scale;
            set
            {
                _scale = value;
                if (value is not null)
                {
                    Maximum = value.Maximum;
                }

                Invalidate();
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the value applies; otherwise "–" is shown and the thumb marks the
        /// closest value.
        /// </summary>
        public bool HasValue
        {
            get => _hasValue;
            set
            {
                if (value != _hasValue)
                {
                    _hasValue = value;
                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the text reported to screen readers instead of the number (empty for the number).
        /// </summary>
        public string Description
        {
            get => _description;
            set
            {
                string text = value ?? string.Empty;
                if (!string.Equals(text, _description, StringComparison.Ordinal))
                {
                    _description = text;
                    AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                }
            }
        }

        /// <summary>Gets the horizontal center of the thumb in pixels.</summary>
        public int ThumbCenter
        {
            get
            {
                GetTrack(out float left, out float right, out _);
                return (int)Math.Round(left + ((right - left) * PositionOf(_value)));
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

        /// <summary>Measures the width the longest value needs, in pixels.</summary>
        /// <returns>The width.</returns>
        public int MeasureValue()
        {
            return MeasureValueColumn();
        }

        /// <summary>
        /// Gets or sets the width of the value column shared with other sliders, in pixels (0 for its own width).
        /// </summary>
        public int SharedValueColumnWidth
        {
            get => _sharedValueColumn;
            set
            {
                int width = Math.Max(0, value);
                if (width != _sharedValueColumn)
                {
                    _sharedValueColumn = width;
                    Invalidate();
                }
            }
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            _valueColumn = MeasureValueColumn();
            return LabelColumnWidth + ValueColumnWidth() + Px((Gap * 2) + MinimumTrack);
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
            TextRenderer.DrawText(g, _hasValue ? FormatValue(_value) : "–", Font, valueRect, valueColor, surface, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            GetTrack(out float left, out float right, out float centerY);
            float trackHeight = PxF(TrackHeight);
            float thumb = PxF(ThumbSize);
            float radius = thumb / 2f;
            float thumbX = left + ((right - left) * PositionOf(_value));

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

            if (_scale is not null)
            {
                DrawMarks(g, _scale, left, right, centerY, trackHeight, fill, track);
            }

            var thumbRect = new RectangleF(thumbX - radius, centerY - radius, thumb, thumb);
            g.FillEllipse(UiTheme.Brush(Enabled ? p.Thumb : ThemePalette.Blend(p.Thumb, surface, 0.6f)), thumbRect);
            g.DrawEllipse(UiTheme.Pen(p.ThumbBorder, 1f), thumbRect);

            var focusRect = RectangleF.Inflate(thumbRect, PxF(2.5f), PxF(2.5f));
            DrawFocus(g, focusRect, (ThumbSize / 2f) + 2.5f);
        }

        private void DrawMarks(Graphics g, ISliderScale scale, float left, float right, float centerY, float size, Color fill, Color track)
        {
            Color text = Palette.SubtleText;
            Color surface = Surface;
            foreach (int mark in scale.Marks)
            {
                // Light dots on the filled part, darker dots on the rest.
                Color color = mark < _value ? ThemePalette.Blend(surface, fill, 0.8f) : ThemePalette.Blend(text, track, 0.7f);
                float x = left + ((right - left) * (float)scale.ToPosition(mark));
                g.FillEllipse(UiTheme.Brush(color), x - (size / 2f), centerY - (size / 2f), size, size);
            }
        }

        private float PositionOf(int value)
        {
            return _scale is null ? (float)value / _maximum : (float)_scale.ToPosition(value);
        }

        private string FormatValue(int value)
        {
            return _scale is null ? value.ToString(CultureInfo.CurrentCulture) : _scale.Format(value);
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
            return Math.Max(_sharedValueColumn, _valueColumn > 0 ? _valueColumn : Px(ValueWidth));
        }

        private int MeasureValueColumn()
        {
            // Wide enough for the largest value in the current font.
            return Math.Max(Px(ValueWidth), MeasurePaddedLine(FormatValue(_maximum), Font));
        }

        private int ValueAt(int x)
        {
            GetTrack(out float left, out float right, out _);
            if (right <= left)
            {
                return _value;
            }

            float fraction = (x - left) / (right - left);
            fraction = Math.Max(0f, Math.Min(1f, fraction));
            return _scale is null ? (int)Math.Round(fraction * _maximum) : _scale.FromPosition(fraction);
        }

        private void SetByUser(int value)
        {
            int before = _value;
            Value = value;

            // Choosing the closest value also counts when the slider had no value of its own.
            if (_value != before || !_hasValue)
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
                get => _owner.Description.Length > 0 ? _owner.Description : _owner.FormatValue(_owner.Value);
                set
                {
                }
            }
        }
    }
}
