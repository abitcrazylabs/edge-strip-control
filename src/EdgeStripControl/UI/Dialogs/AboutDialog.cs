using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>
    /// The About window: icon, name, version and license, copyright, project page and settings folder (copy, or open
    /// in the browser / File Explorer), Check for updates (opens the Releases page), OK.
    /// </summary>
    internal sealed class AboutDialog : ThemedDialog
    {
        /// <summary>The settings folder as shown and copied; the user name is not shown.</summary>
        private const string SettingsFolderText = @"%APPDATA%\EdgeStripControl";

        /// <summary>Left out when the project address is shown (it is kept when copying).</summary>
        private const string HttpsPrefix = "https://";

        private const int CopiedNoticeMs = 1500;
        private const Keys DiagnosticsKeys = Keys.Control | Keys.Shift | Keys.Oemtilde;

        private readonly IShellLauncher _launcher;
        private readonly ToolTip _toolTip;

        /// <summary>Initializes a new instance of the <see cref="AboutDialog"/> class.</summary>
        /// <param name="launcher">Opens the Releases page, the project page, and the settings folder.</param>
        /// <param name="version">The program version, for example "0.1.0".</param>
        public AboutDialog(IShellLauncher launcher, string version)
            : base(Strings.AboutTitle)
        {
            _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
            _toolTip = new ToolTip();
            StartPosition = FormStartPosition.CenterScreen;

            string versionText = string.Format(CultureInfo.CurrentCulture, Strings.AboutVersion, version ?? string.Empty);
            Body.Controls.Add(new AboutHeader(Strings.AppName, versionText));
            Body.Controls.Add(new AboutBrand(Strings.AboutCopyright, Strings.AboutNotAffiliated));

            string projectUrl = _launcher.ProjectPageUrl;
            string projectText = projectUrl.StartsWith(HttpsPrefix, StringComparison.Ordinal) ? projectUrl.Substring(HttpsPrefix.Length) : projectUrl;
            Body.Controls.Add(new TextLabel { Text = Strings.AboutProjectPage, Subtle = true });
            Body.Controls.Add(LinkRow(projectText, projectUrl, Strings.AboutProjectPage, IconButton.OpenLinkGlyph, ShellTarget.ProjectPage));
            Body.Controls.Add(new TextLabel { Text = Strings.AboutSettingsFolder, Subtle = true });
            Body.Controls.Add(LinkRow(SettingsFolderText, SettingsFolderText, Strings.AboutSettingsFolder, IconButton.OpenFolderGlyph, ShellTarget.SettingsFolder));

            // The program never uses the network: the Releases page opens in the browser, next to the version shown
            // above.
            ThemedButton update = AddButton(Strings.AboutCheckUpdates, DialogResult.None, primary: false, closes: false);
            update.Click += (sender, e) => _launcher.Open(ShellTarget.ReleasesPage);

            // Shown modeless, so OK closes the window itself; Esc does the same.
            ThemedButton ok = AddButton(Strings.Ok, DialogResult.OK, primary: true, closes: false);
            ok.Click += (sender, e) => Close();
            CancelButton = ok;
        }

        /// <summary>
        /// Raised when the user presses Ctrl+Shift+` to turn on diagnostics mode.
        /// </summary>
        public event EventHandler? DiagnosticsRequested;

        /// <inheritdoc />
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == DiagnosticsKeys)
            {
                DiagnosticsRequested?.Invoke(this, EventArgs.Empty);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
            }

            base.Dispose(disposing);
        }

        private FormRow LinkRow(string shown, string copied, string name, char openGlyph, ShellTarget target)
        {
            var field = new TextField { ReadOnly = true, Text = shown };
            field.SetAccessibleName(name);

            var copy = new IconButton { Glyph = IconButton.CopyGlyph, AccessibleName = Strings.CopyTooltip };
            copy.Click += (sender, e) => CopyText(copy, copied);
            _toolTip.SetToolTip(copy, Strings.CopyTooltip);

            var open = new IconButton { Glyph = openGlyph, AccessibleName = Strings.OpenTooltip };
            open.Click += (sender, e) => _launcher.Open(target);
            _toolTip.SetToolTip(open, Strings.OpenTooltip);

            var row = new FormRow();
            row.Add(field, fill: true);
            row.Add(copy);
            row.Add(open);
            return row;
        }

        private void CopyText(Control button, string text)
        {
            try
            {
                Clipboard.SetText(text);
                _toolTip.Show(Strings.Copied, button, 0, -button.Height, CopiedNoticeMs);
            }
            catch (ExternalException)
            {
                // The clipboard is in use by another program; the user can try again.
            }
        }

        /// <summary>
        /// The studio logo (36 logical pixels high) with the copyright and "not affiliated" lines beside it.
        /// </summary>
        private sealed class AboutBrand : ThemedControl, IContentWidth
        {
            private const int LogoHeight = 36;
            private const int Gap = 10;
            private const int TopMargin = 6;
            private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            private readonly string _copyright;
            private readonly string _notAffiliated;
            private Bitmap? _logo;
            private bool _logoDark;

            public AboutBrand(string copyright, string notAffiliated)
            {
                _copyright = copyright;
                _notAffiliated = notAffiliated;
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.StaticText;
                AccessibleName = copyright + " " + notAffiliated;
            }

            public int MinimumContentWidth()
            {
                int text = Math.Max(MeasureLine(_copyright, Font).Width, MeasureLine(_notAffiliated, Font).Width);
                return LogoWidth() + Px(Gap) + text;
            }

            public override Size GetPreferredSize(Size proposedSize)
            {
                int text = MeasureLine(_copyright, Font).Height * 2;
                return new Size(proposedSize.Width, Px(TopMargin) + Math.Max(Px(LogoHeight), text));
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _logo?.Dispose();
                    _logo = null;
                }

                base.Dispose(disposing);
            }

            protected override void OnFontChanged(EventArgs e)
            {
                base.OnFontChanged(e);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                ThemePalette p = Palette;
                Bitmap logo = Logo(p.IsDark);

                int top = Px(TopMargin);
                int height = Height - top;
                int logoHeight = Px(LogoHeight);
                int logoWidth = LogoWidth();
                var logoBounds = new Rectangle(0, top + ((height - logoHeight) / 2), logoWidth, logoHeight);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(logo, logoBounds);

                int left = logoWidth + Px(Gap);
                int width = Math.Max(0, Width - left);
                int line = MeasureLine(_copyright, Font).Height;
                int textTop = top + ((height - (line * 2)) / 2);
                TextRenderer.DrawText(g, _copyright, Font, new Rectangle(left, textTop, width, line), p.SubtleText, Surface, Flags);
                TextRenderer.DrawText(g, _notAffiliated, Font, new Rectangle(left, textTop + line, width, line), p.SubtleText, Surface, Flags);
            }

            private Bitmap Logo(bool dark)
            {
                if (_logo is null || _logoDark != dark)
                {
                    _logo?.Dispose();
                    _logo = AppIcons.StudioLogo(dark);
                    _logoDark = dark;
                }

                return _logo;
            }

            private int LogoWidth()
            {
                Bitmap logo = Logo(Palette.IsDark);
                return (int)Math.Round((double)Px(LogoHeight) * logo.Width / logo.Height, MidpointRounding.AwayFromZero);
            }
        }

        /// <summary>
        /// The top of the About window: the application icon, the name, and the version line.
        /// </summary>
        private sealed class AboutHeader : ThemedControl
        {
            /// <summary>Title size relative to the window font (9 pt → 10.5 pt, as before).</summary>
            private const float TitleScale = 10.5f / 9f;

            private const int IconSize = 32;
            private const int Gap = 10;
            private const int RowHeight = 40;

            private readonly string _title;
            private readonly string _version;
            private Icon? _icon;
            private Font? _titleFont;

            public AboutHeader(string title, string version)
            {
                _title = title;
                _version = version;
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.StaticText;
                AccessibleName = title + " " + version;
            }

            public override Size GetPreferredSize(Size proposedSize)
            {
                return new Size(proposedSize.Width, Px(RowHeight));
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _icon?.Dispose();
                    _icon = null;
                    _titleFont?.Dispose();
                    _titleFont = null;
                }

                base.Dispose(disposing);
            }

            protected override void OnFontChanged(EventArgs e)
            {
                base.OnFontChanged(e);
                _titleFont?.Dispose();
                _titleFont = null;
                Invalidate();
            }

            protected override void OnDpiChangedAfterParent(EventArgs e)
            {
                base.OnDpiChangedAfterParent(e);
                _icon?.Dispose();
                _icon = null;
                _titleFont?.Dispose();
                _titleFont = null;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                ThemePalette p = Palette;
                int size = Px(IconSize);
                _icon ??= AppIcons.App(new Size(size, size));
                _titleFont ??= new Font(Font.FontFamily, Font.Size * TitleScale, FontStyle.Regular, Font.Unit);
                g.DrawIcon(_icon, new Rectangle(0, (Height - size) / 2, size, size));

                const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
                int left = size + Px(Gap);
                int width = Math.Max(0, Width - left);
                int half = Height / 2;
                TextRenderer.DrawText(g, _title, _titleFont, new Rectangle(left, 0, width, half), p.Text, Surface, Flags | TextFormatFlags.Bottom);
                TextRenderer.DrawText(g, _version, Font, new Rectangle(left, half, width, Height - half), p.SubtleText, Surface, Flags | TextFormatFlags.Top);
            }
        }
    }
}
