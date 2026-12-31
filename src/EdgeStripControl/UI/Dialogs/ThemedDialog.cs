using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>
    /// Base of the modal dialogs: native frame, themed content (at least 340 logical pixels wide, wider when a row
    /// needs it) with the body on top and right-aligned buttons below.
    /// </summary>
    internal abstract class ThemedDialog : Form, ISurface
    {
        private const int DialogWidth = 340;

        private readonly List<Font> _retiredFonts = new List<Font>();
        private Font _font;
        private readonly StackPanel _root;
        private bool _inLayout;
        private Rectangle? _centerOn;
        private Rectangle? _moveTo;
        private bool _placed;
        private bool _moving;

        /// <summary>Initializes a new instance of the <see cref="ThemedDialog"/> class.</summary>
        /// <param name="title">The window title.</param>
        protected ThemedDialog(string title)
        {
            SuspendLayout();
            _font = UiFonts.CreateWindowFont(DeviceDpi);
            Font = _font;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = title ?? string.Empty;
            BackColor = UiTheme.Current.WindowBack;

            _root = new StackPanel { LogicalPadding = new Padding(14, 10, 14, 12), Spacing = 12 };
            Body = new StackPanel { Spacing = 4 };
            Buttons = new ButtonRow();
            _root.Controls.Add(Body);
            _root.Controls.Add(Buttons);
            Controls.Add(_root);
            ResumeLayout(false);

            // Repaint when the light/dark appearance changes while the dialog is open (for example About).
            UiTheme.Changed += OnThemeChanged;
            OffScreenGuard.Changed += OnTurnedOffMonitorChanged;
        }

        /// <inheritdoc />
        public Color SurfaceColor => UiTheme.Current.WindowBack;

        /// <summary>Gets the panel that holds the dialog's content, top to bottom.</summary>
        protected StackPanel Body { get; }

        /// <summary>Gets the button row.</summary>
        protected ButtonRow Buttons { get; }

        /// <summary>Adds a button.</summary>
        /// <param name="text">The button text.</param>
        /// <param name="result">The dialog result the button stands for.</param>
        /// <param name="primary">Whether this is the primary button (accent color, Enter).</param>
        /// <param name="closes">Whether clicking it closes the dialog with <paramref name="result"/>; otherwise the caller handles the click.</param>
        /// <returns>The button.</returns>
        protected ThemedButton AddButton(string text, DialogResult result, bool primary, bool closes = true)
        {
            var button = new ThemedButton { Text = text, IsPrimary = primary, DialogResult = result };
            if (closes)
            {
                button.Click += (sender, e) => DialogResult = result;
            }

            Buttons.Controls.Add(button);
            if (primary)
            {
                AcceptButton = button;
            }

            if (result == DialogResult.Cancel)
            {
                CancelButton = button;
            }

            return button;
        }

        /// <summary>Shows the dialog modally, centered over <paramref name="owner"/>.</summary>
        /// <param name="owner">The window the dialog belongs to, or <see langword="null"/>.</param>
        /// <returns>The dialog result.</returns>
        public DialogResult ShowDialogOver(IWin32Window? owner)
        {
            Control? control = owner as Control ?? (owner is not null ? Control.FromHandle(owner.Handle) : null);
            Form? form = control?.FindForm();
            if (form is not null && form.IsHandleCreated && form.Visible)
            {
                Rectangle area = form.Bounds;
                Screen primary = Screen.PrimaryScreen;
                StartPosition = FormStartPosition.Manual;
                if (string.Equals(Screen.FromRectangle(area).DeviceName, primary.DeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    _centerOn = area;
                    Location = CenteredIn(area, Size, primary.WorkingArea);
                }
                else
                {
                    _moveTo = area;
                    Location = CenteredIn(primary.WorkingArea, Size, primary.WorkingArea);
                    Opacity = 0;
                }
            }

            return ShowDialog(owner);
        }

        /// <summary>
        /// Recomputes the dialog height after the content changed (for example, a message was shown).
        /// </summary>
        protected void UpdateLayout()
        {
            if (_inLayout)
            {
                return;
            }

            _inLayout = true;
            try
            {
                int width = LogicalToDeviceUnits(UiFonts.ScaleLogical(DialogWidth));
                if (IsHandleCreated)
                {
                    // Texts are measured on the dialog's device context; OnLoad lays the dialog out again.
                    width = Math.Max(width, _root.MinimumContentWidth());
                }

                Body.PerformLayout();
                int height = _root.GetPreferredSize(new Size(width, 0)).Height;
                _root.SetBounds(0, 0, width, height);
                _root.PerformLayout();
                ClientSize = new Size(width, height);
            }
            finally
            {
                _inLayout = false;
            }
        }

        /// <inheritdoc />
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Dark or light title bar to match the content; rounded corners on Windows 11.
            UiTheme.ApplyFrame(this);

            // Use the window font for this monitor's DPI (Windows Forms may have scaled the font while creating the window).
            ApplyUiFont();
        }

        /// <inheritdoc />
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UpdateLayout();
            if (_centerOn is Rectangle area)
            {
                // The final size is known now; center over the owner on its monitor.
                Location = CenteredIn(area, Size, Screen.FromRectangle(area).WorkingArea);
            }
        }

        /// <inheritdoc />
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_moveTo is not Rectangle area)
            {
                _placed = true;
                LeaveOffScreen();
                return;
            }

            // Move over the owner on its monitor; Windows reports the new DPI (OnDpiChanged). Center again
            // with the final size once Windows has finished resizing the window, then show it.
            _moveTo = null;
            Rectangle workingArea = Screen.FromRectangle(area).WorkingArea;
            Location = CenteredIn(area, Size, workingArea);
            BeginInvoke(new Action(() =>
            {
                if (IsDisposed)
                {
                    return;
                }

                UpdateLayout();
                Location = CenteredIn(area, Size, workingArea);
                Opacity = 1;
                _placed = true;
                LeaveOffScreen();
            }));
        }

        /// <inheritdoc />
        protected override void OnResizeBegin(EventArgs e)
        {
            base.OnResizeBegin(e);
            _moving = true;
        }

        /// <inheritdoc />
        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            _moving = false;
            LeaveOffScreen();
        }

        /// <inheritdoc />
        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);

            // Moved without dragging, for example with Win+Shift+arrow; wait until Windows has finished the move.
            if (!_moving && _placed && OffScreenGuard.FindTarget(this) is not null)
            {
                BeginInvoke(new Action(LeaveOffScreen));
            }
        }

        private void OnTurnedOffMonitorChanged(object? sender, EventArgs e)
        {
            LeaveOffScreen();
        }

        /// <summary>
        /// Moves the dialog to a visible screen if its top edge is on a XENEON EDGE that is turned off.
        /// </summary>
        private void LeaveOffScreen()
        {
            if (!_placed || _moving || IsDisposed)
            {
                return;
            }

            Rectangle? target = OffScreenGuard.FindTarget(this)?.WorkingArea;
            if (target is Rectangle area)
            {
                Location = CenteredIn(area, Size, area);

                // Another DPI resizes the dialog afterwards; center it again with its final size.
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed)
                    {
                        Location = CenteredIn(area, Size, area);
                    }
                }));
            }
        }

        /// <summary>
        /// Returns the top-left corner that centers a window of <paramref name="size"/> over <paramref name="area"/>,
        /// kept inside <paramref name="workingArea"/>.
        /// </summary>
        private static Point CenteredIn(Rectangle area, Size size, Rectangle workingArea)
        {
            int x = area.Left + ((area.Width - size.Width) / 2);
            int y = area.Top + ((area.Height - size.Height) / 2);
            x = Math.Max(workingArea.Left, Math.Min(x, workingArea.Right - size.Width));
            y = Math.Max(workingArea.Top, Math.Min(y, workingArea.Bottom - size.Height));
            return new Point(x, y);
        }

        /// <inheritdoc />
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);

            // Windows Forms may have scaled the window font for the new DPI; use the window font of the chosen
            // text size for this monitor's DPI (UiFonts.CreateWindowFont), so text and layout match.
            ApplyUiFont();
            LayoutRefresh.All(_root);
            UpdateLayout();
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            BackColor = UiTheme.Current.WindowBack;
            if (IsHandleCreated)
            {
                UiTheme.ApplyFrame(this);
            }

            Invalidate(true);
        }

        private void ApplyUiFont()
        {
            if (UiFonts.IsWindowFont(Font, DeviceDpi))
            {
                return;
            }

            // The previous font is kept until the window is disposed: Windows Forms may still hold on
            // to it (for example to scale it for another DPI), and a disposed font then fails.
            _retiredFonts.Add(_font);
            _font = UiFonts.CreateWindowFont(DeviceDpi);
            Font = _font;
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UiTheme.Changed -= OnThemeChanged;
                OffScreenGuard.Changed -= OnTurnedOffMonitorChanged;
                _font.Dispose();
                foreach (Font retired in _retiredFonts)
                {
                    retired.Dispose();
                }

                _retiredFonts.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
