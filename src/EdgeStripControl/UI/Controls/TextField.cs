using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// A text field: a borderless native text box, so input methods for Chinese, Japanese, and Korean work, inside a
    /// rounded, themed frame.
    /// </summary>
    internal sealed class TextField : ThemedControl
    {
        private const int FieldHeight = 22;
        private const int HorizontalPadding = 6;

        /// <summary>
        /// Below this difference the native text already draws as large as the custom-drawn text
        /// (fonts differ a little in line spacing), so the window font is used as is.
        /// </summary>
        private const float SameSizeTolerance = 0.15f;

        private const string SampleText = "Ag";

        private readonly TextBox _box;
        private readonly List<Font> _retiredFonts = new List<Font>();
        private Font? _boxFont;

        /// <summary>Initializes a new instance of the <see cref="TextField"/> class.</summary>
        public TextField()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            _box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Multiline = false,
                TabStop = true,
            };
            _box.TextChanged += (sender, e) => OnTextChanged(EventArgs.Empty);
            _box.GotFocus += (sender, e) => Invalidate();
            _box.LostFocus += (sender, e) => Invalidate();
            Controls.Add(_box);
        }

        /// <summary>Gets or sets the text.</summary>
        public override string Text
        {
            // The base constructor may read Text before the text box exists.
            get => _box?.Text ?? string.Empty;
            set
            {
                if (_box is not null)
                {
                    _box.Text = value ?? string.Empty;
                }
            }
        }

        /// <summary>Gets or sets a value indicating whether the text can only be read and copied.</summary>
        public bool ReadOnly
        {
            get => _box.ReadOnly;
            set => _box.ReadOnly = value;
        }

        /// <summary>Gets or sets a value indicating whether the field shows several lines with a vertical scroll bar.</summary>
        public bool Multiline
        {
            get => _box.Multiline;
            set
            {
                _box.Multiline = value;
                _box.ScrollBars = value ? ScrollBars.Vertical : ScrollBars.None;
                _box.WordWrap = value;
                PerformLayout();
            }
        }

        /// <summary>Gets or sets the height in logical units (used when <see cref="Multiline"/> is set).</summary>
        public int LogicalHeight { get; set; } = FieldHeight;

        /// <summary>
        /// Adds text at the end and scrolls to it.
        /// </summary>
        /// <param name="text">The text to add.</param>
        public void AppendText(string text)
        {
            _box.AppendText(text ?? string.Empty);
        }

        /// <summary>Gets or sets the most characters that can be typed.</summary>
        public int MaxLength
        {
            get => _box.MaxLength;
            set => _box.MaxLength = value;
        }

        /// <summary>
        /// Moves the keyboard focus into the field and selects all text.
        /// </summary>
        public void FocusAndSelectAll()
        {
            _box.Focus();
            _box.SelectAll();
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(_box.Multiline ? LogicalHeight : FieldHeight));
        }

        /// <summary>
        /// Sets the name a screen reader announces for the field.
        /// </summary>
        /// <param name="name">The name, usually the label text.</param>
        public void SetAccessibleName(string name)
        {
            _box.AccessibleName = name;
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateBoxFont();
        }

        /// <inheritdoc />
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateBoxFont();
        }

        /// <inheritdoc />
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateBoxFont();
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _boxFont?.Dispose();
                _boxFont = null;
                foreach (Font retired in _retiredFonts)
                {
                    retired.Dispose();
                }

                _retiredFonts.Clear();
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            int pad = Px(HorizontalPadding);
            if (_box.Multiline)
            {
                int inset = Px(3);
                _box.SetBounds(pad, inset, Math.Max(0, Width - pad - inset), Math.Max(0, Height - (inset * 2)));
                return;
            }

            int height = _box.PreferredHeight;
            _box.SetBounds(pad, Math.Max(0, (Height - height) / 2), Math.Max(0, Width - (pad * 2)), height);
        }

        /// <summary>
        /// Gives the native text box a font that draws as large as the custom-drawn texts around it.
        /// </summary>
        private void UpdateBoxFont()
        {
            Font font = Font;
            float ratio = 1f;
            if (IsHandleCreated && font.Height > 0)
            {
                using (Graphics g = CreateGraphics())
                {
                    int drawn = TextRenderer.MeasureText(g, SampleText, font, Size.Empty, MeasureLineFlags).Height;
                    ratio = (float)drawn / font.Height;
                }
            }

            if (_boxFont is not null)
            {
                // The text box may still use it until the new font is set; released with the control.
                _retiredFonts.Add(_boxFont);
                _boxFont = null;
            }

            if (Math.Abs(ratio - 1f) < SameSizeTolerance)
            {
                _box.Font = font;
            }
            else
            {
                _boxFont = new Font(font.FontFamily, font.Size * ratio, font.Style, font.Unit);
                _box.Font = _boxFont;
            }

            PerformLayout();
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette;

            // The native text box takes its colors from here, so it follows the theme.
            if (_box.BackColor != p.FieldBack)
            {
                _box.BackColor = p.FieldBack;
            }

            if (_box.ForeColor != p.Text)
            {
                _box.ForeColor = p.Text;
            }

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = PxF(4f);
            Drawing.FillRounded(g, UiTheme.Brush(p.FieldBack), bounds, radius);
            Drawing.DrawRounded(g, UiTheme.Pen(_box.Focused ? p.Accent : p.Border, 1f), bounds, radius);
        }
    }
}
