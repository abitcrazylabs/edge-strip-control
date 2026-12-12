using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>A rounded box with wrapped warning text, for example the system gesture conflict warning.</summary>
    internal sealed class NoticeBox : ThemedControl, ISurface
    {
        private const int HorizontalPadding = 8;
        private const int VerticalPadding = 4;
        private const int ButtonGap = 8;
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        /// <summary>Initializes a new instance of the <see cref="NoticeBox"/> class without a button.</summary>
        public NoticeBox()
            : this(withAction: false)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="NoticeBox"/> class.</summary>
        /// <param name="withAction">Whether the box has a button on the right (<see cref="ActionButton"/>).</param>
        public NoticeBox(bool withAction)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
            if (withAction)
            {
                ActionButton = new ThemedButton();
                Controls.Add(ActionButton);
            }
        }

        /// <summary>Gets the button on the right, or <see langword="null"/> when the box has none.</summary>
        public ThemedButton? ActionButton { get; }

        /// <inheritdoc />
        public Color SurfaceColor => Palette.WarningBack;

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : Width;
            Size text = MeasureWrapped(Text, Font, TextWidth(width), Flags);
            int content = Math.Max(text.Height, ButtonSize().Height);
            return new Size(width, content + Px(VerticalPadding * 2));
        }

        /// <inheritdoc />
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibleName = Text;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (ActionButton is null)
            {
                return;
            }

            Size size = ButtonSize();
            ActionButton.SetBounds(Width - Px(HorizontalPadding) - size.Width, (Height - size.Height) / 2, size.Width, size.Height);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette;
            var bounds = new RectangleF(0f, 0f, Width, Height);
            Drawing.FillRounded(g, UiTheme.Brush(p.WarningBack), bounds, PxF(4f));

            // With a button, the text is centered vertically next to it.
            int textWidth = TextWidth(Width);
            int innerHeight = Math.Max(0, Height - Px(VerticalPadding * 2));
            int top = Px(VerticalPadding);
            if (ActionButton is not null)
            {
                int textHeight = MeasureWrapped(Text, Font, textWidth, Flags).Height;
                top += Math.Max(0, (innerHeight - textHeight) / 2);
            }

            var textBounds = new Rectangle(Px(HorizontalPadding), top, textWidth, Math.Max(0, Height - top - Px(VerticalPadding)));
            TextRenderer.DrawText(g, Text, Font, textBounds, p.WarningText, p.WarningBack, Flags);
        }

        private Size ButtonSize()
        {
            return ActionButton is null ? Size.Empty : ActionButton.GetPreferredSize(Size.Empty);
        }

        private int TextWidth(int width)
        {
            int button = ActionButton is null ? 0 : ButtonSize().Width + Px(ButtonGap);
            return Math.Max(1, width - Px(HorizontalPadding * 2) - button);
        }
    }
}
