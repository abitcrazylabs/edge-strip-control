using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>
    /// State of the status dot next to the device name.
    /// </summary>
    internal enum StatusDot
    {
        /// <summary>Hollow gray dot: not connected.</summary>
        NotConnected = 0,

        /// <summary>Green dot: connected and on.</summary>
        On = 1,

        /// <summary>Gray dot: connected but the screen is off.</summary>
        Off = 2,
    }

    /// <summary>
    /// The device row of the main window: status dot and device name on the left, the power label
    /// and switch on the right.
    /// </summary>
    internal sealed class DeviceHeader : ThemedControl, ISurface
    {
        private const int RowHeight = 26;
        private const int DotSize = 7;
        private const int Gap = 8;

        private string _deviceName = string.Empty;
        private string _powerLabel = string.Empty;
        private StatusDot _dot;

        /// <summary>Initializes a new instance of the <see cref="DeviceHeader"/> class.</summary>
        public DeviceHeader()
        {
            PowerSwitch = new ToggleSwitch();
            Controls.Add(PowerSwitch);
        }

        /// <summary>Gets the power switch.</summary>
        public ToggleSwitch PowerSwitch { get; }

        /// <inheritdoc />
        public Color SurfaceColor => Surface;

        /// <summary>Gets or sets the device name.</summary>
        public string DeviceName
        {
            get => _deviceName;
            set
            {
                _deviceName = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>Gets or sets the label next to the power switch.</summary>
        public string PowerLabel
        {
            get => _powerLabel;
            set
            {
                _powerLabel = value ?? string.Empty;
                PowerSwitch.AccessibleName = _powerLabel;
                Invalidate();
                PerformLayout();
            }
        }

        /// <summary>Gets or sets the status dot.</summary>
        public StatusDot Dot
        {
            get => _dot;
            set
            {
                _dot = value;
                Invalidate();
            }
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(RowHeight));
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs levent)
        {
            Size size = PowerSwitch.GetPreferredSize(Size.Empty);
            PowerSwitch.SetBounds(Width - size.Width, (Height - size.Height) / 2, size.Width, size.Height);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemePalette p = Palette;
            Color surface = Surface;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dot = PxF(DotSize);
            var dotRect = new RectangleF(PxF(2f), (Height - dot) / 2f, dot, dot);
            switch (_dot)
            {
                case StatusDot.On:
                    g.FillEllipse(UiTheme.Brush(p.DotOn), dotRect);
                    break;
                case StatusDot.Off:
                    g.FillEllipse(UiTheme.Brush(p.DotOff), dotRect);
                    break;
                default:
                    g.DrawEllipse(UiTheme.Pen(p.DotNotConnected, PxF(1.2f)), dotRect);
                    break;
            }

            // Measured on the same device context as it is drawn, without ellipsis flags, plus a little
            // slack (ThemedControl.MeasureLine), so the label is never cut to "…" while there is room.
            const TextFormatFlags Flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            int powerRight = PowerSwitch.Left - Px(Gap / 2);
            Size powerSize = TextRenderer.MeasureText(g, _powerLabel, Font, Size.Empty, MeasureLineFlags);
            powerSize.Width += Px(TextSlack);
            int powerLeft = Math.Max(0, powerRight - powerSize.Width);
            Color powerColor = PowerSwitch.Enabled ? p.SubtleText : ThemePalette.Blend(p.SubtleText, surface, 0.6f);
            TextRenderer.DrawText(g, _powerLabel, Font, new Rectangle(powerLeft, 0, powerRight - powerLeft, Height), powerColor, surface, Flags | TextFormatFlags.Right);

            int nameLeft = Px(DotSize + 2 + Gap);
            TextRenderer.DrawText(g, _deviceName, Font, new Rectangle(nameLeft, 0, Math.Max(0, powerLeft - nameLeft - Px(Gap)), Height), p.Text, surface, Flags | TextFormatFlags.Left);
        }
    }
}
