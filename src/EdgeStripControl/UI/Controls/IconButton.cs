using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// A small square button (24 × 22 logical pixels) that shows one icon from the Windows icon font.
    /// </summary>
    internal sealed class IconButton : ThemedControl
    {
        /// <summary>The "Save" icon (U+E74E in both icon fonts).</summary>
        public const char SaveGlyph = '\uE74E';

        /// <summary>The "More" icon, three dots (U+E712 in both icon fonts).</summary>
        public const char MoreGlyph = '\uE712';

        /// <summary>The "Copy" icon (U+E8C8 in both icon fonts).</summary>
        public const char CopyGlyph = '\uE8C8';

        /// <summary>The "Open in new window" icon, for web pages (U+E8A7 in both icon fonts).</summary>
        public const char OpenLinkGlyph = '\uE8A7';

        /// <summary>The "Open folder" icon (U+E838 in both icon fonts).</summary>
        public const char OpenFolderGlyph = '\uE838';

        private const int ButtonWidth = 24;
        private const int ButtonHeight = 22;
        private const float GlyphPixels = 12f;
        private const string FluentIconFont = "Segoe Fluent Icons";
        private const string Mdl2IconFont = "Segoe MDL2 Assets";

        private Font? _glyphFont;
        private bool _hover;
        private bool _pressed;

        /// <summary>Initializes a new instance of the <see cref="IconButton"/> class.</summary>
        public IconButton()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        /// <summary>Gets or sets the icon character.</summary>
        public char Glyph { get; set; }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Px(ButtonWidth), Px(ButtonHeight));
        }

        /// <summary>Raises <see cref="Control.Click"/> if the button is enabled.</summary>
        public void PerformClick()
        {
            if (Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _glyphFont?.Dispose();
                _glyphFont = null;
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            // The text size may have changed; the glyph is sized with it.
            base.OnFontChanged(e);
            _glyphFont?.Dispose();
            _glyphFont = null;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            _glyphFont?.Dispose();
            _glyphFont = null;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _pressed = e.Button == MouseButtons.Left;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                PerformClick();
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette;
            Color surface = Surface;
            Color back = _hover || _pressed ? p.Hover : p.CardBack;
            Color border = p.Border;
            Color glyph = p.SubtleText;
            if (!Enabled)
            {
                back = ThemePalette.Blend(back, surface, 0.4f);
                border = ThemePalette.Blend(border, surface, 0.4f);
                glyph = ThemePalette.Blend(glyph, back, 0.4f);
            }

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = PxF(4f);
            Drawing.FillRounded(g, UiTheme.Brush(back), bounds, radius);
            Drawing.DrawRounded(g, UiTheme.Pen(border, 1f), bounds, radius);
            TextRenderer.DrawText(
                g,
                new string(Glyph, 1),
                GlyphFont(),
                ClientRectangle,
                glyph,
                back,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            DrawFocus(g, RectangleF.Inflate(bounds, -PxF(1.5f), -PxF(1.5f)), 3f);
        }

        private Font GlyphFont()
        {
            if (_glyphFont is null)
            {
                // A missing font is silently replaced by GDI+; check the name to pick the one that exists.
                float size = PxF(GlyphPixels);
                var fluent = new Font(FluentIconFont, size, FontStyle.Regular, GraphicsUnit.Pixel);
                if (string.Equals(fluent.Name, FluentIconFont, StringComparison.OrdinalIgnoreCase))
                {
                    _glyphFont = fluent;
                }
                else
                {
                    fluent.Dispose();
                    _glyphFont = new Font(Mdl2IconFont, size, FontStyle.Regular, GraphicsUnit.Pixel);
                }
            }

            return _glyphFont;
        }
    }
}
