using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// Replaces the display page when the device cannot be adjusted (not found, connecting, error, screen off, no
    /// picture signal): a title, an explanation, an optional numbered list of things to check (left-aligned), and an
    /// optional button.
    /// </summary>
    internal sealed class StatusPanel : ThemedControl, ISurface
    {
        /// <summary>Title size relative to the window font (9 pt → 10.5 pt, as before).</summary>
        private const float TitleScale = 10.5f / 9f;

        private const int Gap = 6;
        private const int SidePadding = 16;

        /// <summary>Space between the items of the list.</summary>
        private const int ItemGap = 4;

        /// <summary>Space between an item number and its text.</summary>
        private const int NumberGap = 4;

        private const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        private const TextFormatFlags LeftFlags = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

        private static readonly char[] LineBreaks = { '\r', '\n' };

        private string _title = string.Empty;
        private string _text = string.Empty;
        private string[] _details = Array.Empty<string>();
        private Font? _titleFont;

        /// <summary>Initializes a new instance of the <see cref="StatusPanel"/> class.</summary>
        public StatusPanel()
        {
            ActionButton = new ThemedButton { IsPrimary = true };
            Controls.Add(ActionButton);
        }

        /// <summary>Gets the action button (hidden when it has no text).</summary>
        public ThemedButton ActionButton { get; }

        /// <summary>Gets or sets the minimum height in pixels (the height of the replaced page).</summary>
        public int MinimumContentHeight { get; set; }

        /// <inheritdoc />
        public Color SurfaceColor => Surface;

        /// <summary>
        /// Sets the content.
        /// </summary>
        /// <param name="title">The title.</param>
        /// <param name="text">The explanation, or an empty string.</param>
        /// <param name="buttonText">The button text, or an empty string for no button.</param>
        public void SetContent(string title, string text, string buttonText)
        {
            SetContent(title, text, buttonText, string.Empty);
        }

        /// <summary>
        /// Sets the content with a numbered list of things to check.
        /// </summary>
        /// <param name="title">The title.</param>
        /// <param name="text">The explanation, or an empty string.</param>
        /// <param name="buttonText">The button text, or an empty string for no button.</param>
        /// <param name="details">The list items, one per line (numbered when shown), or an empty string for no list.</param>
        public void SetContent(string title, string text, string buttonText, string details)
        {
            _title = title ?? string.Empty;
            _text = text ?? string.Empty;
            _details = SplitLines(details);
            ActionButton.Text = buttonText ?? string.Empty;
            ActionButton.Visible = ActionButton.Text.Length > 0;
            AccessibleName = _title;
            AccessibleDescription = _details.Length == 0 ? _text : _text + Environment.NewLine + string.Join(Environment.NewLine, _details);
            PerformLayout();
            Invalidate();
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : Width;
            return new Size(width, Math.Max(MinimumContentHeight, ContentHeight(width)));
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont?.Dispose();
                _titleFont = null;
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            _titleFont?.Dispose();
            _titleFont = null;
            base.OnFontChanged(e);
        }

        /// <inheritdoc />
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            _titleFont?.Dispose();
            _titleFont = null;
            base.OnDpiChangedAfterParent(e);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            int y = ((Height - InnerHeight(Width)) / 2) + TitleHeight(Width) + Px(Gap * 2);
            if (_text.Length > 0)
            {
                y += Px(Gap) + TextHeight(Width);
            }

            if (_details.Length > 0)
            {
                y += Px(Gap * 2) + DetailsHeight(Width);
            }

            Size size = ActionButton.GetPreferredSize(Size.Empty);
            ActionButton.SetBounds((Width - size.Width) / 2, y, size.Width, size.Height);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            Color surface = Surface;
            int width = Math.Max(0, Width - Px(SidePadding * 2));
            int y = (Height - InnerHeight(Width)) / 2;
            int titleHeight = TitleHeight(Width);
            TextRenderer.DrawText(g, _title, TitleFont, new Rectangle(Px(SidePadding), y, width, titleHeight), p.Text, surface, CenterFlags);
            y += titleHeight;
            if (_text.Length > 0)
            {
                y += Px(Gap);
                int textHeight = TextHeight(Width);
                TextRenderer.DrawText(g, _text, Font, new Rectangle(Px(SidePadding), y, width, textHeight), p.SubtleText, surface, CenterFlags);
                y += textHeight;
            }

            if (_details.Length > 0)
            {
                y += Px(Gap * 2);
                int numberWidth = NumberWidth();
                int itemX = Px(SidePadding) + numberWidth + Px(NumberGap);
                int itemWidth = Math.Max(1, Width - itemX - Px(SidePadding));
                for (int i = 0; i < _details.Length; i++)
                {
                    int itemHeight = Measure(_details[i], Font, itemWidth, LeftFlags);
                    TextRenderer.DrawText(g, Number(i), Font, new Rectangle(Px(SidePadding), y, numberWidth, itemHeight), p.SubtleText, surface, TextFormatFlags.Right | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, _details[i], Font, new Rectangle(itemX, y, itemWidth, itemHeight), p.SubtleText, surface, LeftFlags);
                    y += itemHeight + Px(ItemGap);
                }
            }
        }

        private static string[] SplitLines(string? details)
        {
            if (string.IsNullOrEmpty(details))
            {
                return Array.Empty<string>();
            }

            string[] lines = details!.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = lines[i].Trim();
            }

            return Array.FindAll(lines, line => line.Length > 0);
        }

        private static string Number(int index)
        {
            return (index + 1).ToString(CultureInfo.InvariantCulture) + ".";
        }

        private Font TitleFont => _titleFont ??= new Font(Font.FontFamily, Font.Size * TitleScale, FontStyle.Regular, Font.Unit);

        private int ContentHeight(int width)
        {
            return InnerHeight(width) + Px(Gap * 4);
        }

        private int InnerHeight(int width)
        {
            int height = TitleHeight(width);
            if (_text.Length > 0)
            {
                height += Px(Gap) + TextHeight(width);
            }

            if (_details.Length > 0)
            {
                height += Px(Gap * 2) + DetailsHeight(width);
            }

            if (ActionButton.Text.Length > 0)
            {
                height += Px(Gap * 2) + ActionButton.GetPreferredSize(Size.Empty).Height;
            }

            return height;
        }

        private int TitleHeight(int width)
        {
            return Measure(_title, TitleFont, width);
        }

        private int TextHeight(int width)
        {
            return _text.Length == 0 ? 0 : Measure(_text, Font, width - Px(SidePadding * 2), CenterFlags);
        }

        private int DetailsHeight(int width)
        {
            if (_details.Length == 0)
            {
                return 0;
            }

            int itemWidth = Math.Max(1, width - Px(SidePadding * 2) - NumberWidth() - Px(NumberGap));
            int height = 0;
            foreach (string item in _details)
            {
                height += Measure(item, Font, itemWidth, LeftFlags);
            }

            return height + (Px(ItemGap) * (_details.Length - 1));
        }

        private int NumberWidth()
        {
            return TextRenderer.MeasureText(Number(_details.Length - 1), Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
        }

        private int Measure(string text, Font font, int width)
        {
            return Measure(text, font, width - Px(SidePadding * 2), CenterFlags);
        }

        private static int Measure(string text, Font font, int textWidth, TextFormatFlags flags)
        {
            var proposed = new Size(Math.Max(1, textWidth), int.MaxValue);
            return TextRenderer.MeasureText(text, font, proposed, flags).Height;
        }
    }
}
