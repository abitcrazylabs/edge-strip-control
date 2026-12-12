using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// A drop-down button (22 logical pixels high) that shows the current choice and opens a themed menu of choices.
    /// </summary>
    internal sealed class DropDownButton : ThemedControl, IContentWidth
    {
        private const int ButtonHeight = 22;
        private const int TextPadding = 8;
        private const int ChevronArea = 18;
        private const int ChevronSize = 8;
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        private bool _hover;
        private string[] _choices = Array.Empty<string>();

        /// <summary>Initializes a new instance of the <see cref="DropDownButton"/> class.</summary>
        public DropDownButton()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.ButtonDropDown;
        }

        /// <summary>Gets or sets a value indicating whether the menu opens above the button.</summary>
        public bool OpenUp { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the menu is at least as wide as the button (the default).
        /// </summary>
        public bool MenuMatchesWidth { get; set; } = true;

        /// <summary>
        /// Gets or sets the method that adds the choices to a newly created menu each time it opens.
        /// </summary>
        public Action<ContextMenuStrip>? FillMenu { get; set; }

        /// <summary>
        /// Sets the texts of all choices, so the button is wide enough for the longest one and keeps its width when
        /// another choice is selected.
        /// </summary>
        /// <param name="choices">The texts of all choices.</param>
        public void SetChoices(params string[] choices)
        {
            _choices = choices ?? Array.Empty<string>();
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            int widest = 0;
            foreach (string choice in _choices)
            {
                widest = Math.Max(widest, MeasureLine(choice, Font).Width);
            }

            return widest == 0 ? 0 : widest + Px(TextPadding + ChevronArea);
        }

        /// <summary>
        /// Opens the menu, unless the button is disabled or has no choices.
        /// </summary>
        public void OpenMenu()
        {
            if (!Enabled || FillMenu is null)
            {
                return;
            }

            ContextMenuStrip menu = ThemedMenu.Create(this);
            FillMenu(menu);
            if (menu.Items.Count == 0)
            {
                menu.Dispose();
                return;
            }

            ThemedMenu.Show(menu, this, OpenUp, alignRight: false, matchOwnerWidth: MenuMatchesWidth);
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(MeasureLine(Text, Font).Width + Px(TextPadding + ChevronArea), Px(ButtonHeight));
        }

        /// <inheritdoc />
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new DropDownAccessibleObject(this);
        }

        /// <inheritdoc />
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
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
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                OpenMenu();
            }
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            bool open = e.KeyCode == Keys.Space
                || e.KeyCode == Keys.Enter
                || e.KeyCode == Keys.F4
                || (e.Alt && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up));
            if (open)
            {
                OpenMenu();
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
            Color back = _hover && Enabled ? p.Hover : p.CardBack;
            Color border = p.Border;
            Color text = p.Text;
            Color chevron = p.SubtleText;
            if (!Enabled)
            {
                back = ThemePalette.Blend(back, surface, 0.4f);
                border = ThemePalette.Blend(border, surface, 0.4f);
                text = ThemePalette.Blend(text, back, 0.4f);
                chevron = ThemePalette.Blend(chevron, back, 0.4f);
            }

            var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = PxF(4f);
            Drawing.FillRounded(g, UiTheme.Brush(back), bounds, radius);
            Drawing.DrawRounded(g, UiTheme.Pen(border, 1f), bounds, radius);

            int left = Px(TextPadding);
            int right = Width - Px(ChevronArea);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Math.Max(0, right - left), Height), text, back, Flags);

            var center = new PointF(Width - (PxF(ChevronArea) / 2f), Height / 2f);
            Drawing.DrawChevron(g, UiTheme.Pen(chevron, PxF(1.3f)), center, PxF(ChevronSize), OpenUp);
            DrawFocus(g, RectangleF.Inflate(bounds, -PxF(1.5f), -PxF(1.5f)), 3f);
        }

        /// <summary>
        /// Reports the button with the current choice as its value.
        /// </summary>
        private sealed class DropDownAccessibleObject : ControlAccessibleObject
        {
            private readonly DropDownButton _owner;

            public DropDownAccessibleObject(DropDownButton owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override AccessibleRole Role => AccessibleRole.ButtonDropDown;

            public override string Value
            {
                get => _owner.Text;
                set
                {
                    // The value is chosen from the menu only.
                }
            }

            public override void DoDefaultAction()
            {
                _owner.OpenMenu();
            }
        }
    }
}
