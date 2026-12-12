using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>An on/off switch (28 × 16 logical pixels).</summary>
    internal sealed class ToggleSwitch : ThemedControl
    {
        private const int SwitchWidth = 28;
        private const int SwitchHeight = 16;
        private const int KnobSize = 12;

        private bool _checked;

        /// <summary>Initializes a new instance of the <see cref="ToggleSwitch"/> class.</summary>
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton;
        }

        /// <summary>
        /// Raised when the user toggles the switch (not when it is set by code).
        /// </summary>
        public event EventHandler? UserToggled;

        /// <summary>Gets or sets a value indicating whether the switch is on.</summary>
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                }
            }
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Px(SwitchWidth + 4), Px(SwitchHeight + 4));
        }

        /// <inheritdoc />
        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new SwitchAccessibleObject(this);
        }

        /// <inheritdoc />
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Toggle();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Toggle();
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
            float w = PxF(SwitchWidth);
            float h = PxF(SwitchHeight);
            var track = new RectangleF((Width - w) / 2f, (Height - h) / 2f, w, h);
            Color trackColor = _checked ? p.Accent : p.Track;
            Color knobColor = _checked ? p.AccentText : p.Thumb;
            if (!Enabled)
            {
                trackColor = ThemePalette.Blend(trackColor, surface, 0.4f);
                knobColor = ThemePalette.Blend(knobColor, surface, 0.4f);
            }

            Drawing.FillRounded(g, UiTheme.Brush(trackColor), track, h / 2f);
            float knob = PxF(KnobSize);
            float inset = (h - knob) / 2f;
            float x = _checked ? track.Right - inset - knob : track.Left + inset;
            g.FillEllipse(UiTheme.Brush(knobColor), x, track.Top + inset, knob, knob);
            DrawFocus(g, RectangleF.Inflate(track, PxF(1.5f), PxF(1.5f)), (SwitchHeight / 2f) + 1.5f);
        }

        private void Toggle()
        {
            if (!Enabled)
            {
                return;
            }

            Checked = !Checked;
            UserToggled?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Reports the switch as a check button with its checked state.
        /// </summary>
        private sealed class SwitchAccessibleObject : ControlAccessibleObject
        {
            private readonly ToggleSwitch _owner;

            public SwitchAccessibleObject(ToggleSwitch owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override AccessibleRole Role => AccessibleRole.CheckButton;

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = base.State;
                    return _owner.Checked ? state | AccessibleStates.Checked : state;
                }
            }

            public override string DefaultAction => string.Empty;
        }
    }
}
