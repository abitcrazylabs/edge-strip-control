using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Controls;

namespace EdgeStripControl.UI.Theme
{
    /// <summary>Creates drop-down menus drawn with the current palette.</summary>
    internal static class ThemedMenu
    {
        /// <summary>Creates an empty menu that uses the owner's font and the themed renderer.</summary>
        /// <param name="owner">The control that opens the menu.</param>
        /// <returns>The menu.</returns>
        public static ContextMenuStrip Create(Control owner)
        {
            if (owner is null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            var menu = new ContextMenuStrip();
            Style(menu, owner.Font, owner.LogicalToDeviceUnits(2));
            return menu;
        }

        /// <summary>
        /// Gives a menu or submenu the themed look: renderer, font, check margin, and small rounded
        /// corners on Windows 11.
        /// </summary>
        /// <param name="dropDown">The menu or submenu.</param>
        /// <param name="font">The font.</param>
        /// <param name="padding">The inner padding in pixels.</param>
        public static void Style(ToolStripDropDownMenu dropDown, Font font, int padding)
        {
            if (dropDown is null)
            {
                throw new ArgumentNullException(nameof(dropDown));
            }

            dropDown.Renderer = new ThemedMenuRenderer();
            dropDown.ShowImageMargin = false;
            dropDown.ShowCheckMargin = true;
            dropDown.Font = font;
            dropDown.Padding = new Padding(padding);
            dropDown.HandleCreated += (sender, e) => UiTheme.ApplyPopupFrame(dropDown);
        }

        /// <summary>Adds an item.</summary>
        /// <param name="menu">The menu.</param>
        /// <param name="text">The item text.</param>
        /// <param name="isChecked">Whether the item shows a check mark.</param>
        /// <param name="enabled">Whether the item can be chosen.</param>
        /// <param name="onClick">Runs when the item is chosen; <see langword="null"/> for none.</param>
        /// <returns>The item.</returns>
        public static ToolStripMenuItem AddItem(ToolStripDropDown menu, string text, bool isChecked, bool enabled, EventHandler? onClick)
        {
            if (menu is null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            var item = new ToolStripMenuItem((text ?? string.Empty).Replace("&", "&&"))
            {
                Checked = isChecked,
                Enabled = enabled,
            };

            if (onClick is not null)
            {
                item.Click += onClick;
            }

            menu.Items.Add(item);
            return item;
        }

        /// <summary>
        /// Adds a separator line.
        /// </summary>
        /// <param name="menu">The menu.</param>
        public static void AddSeparator(ToolStripDropDown menu)
        {
            if (menu is null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            menu.Items.Add(new ToolStripSeparator());
        }

        /// <summary>
        /// Shows the menu next to a control and disposes it after it closes.
        /// </summary>
        /// <param name="menu">The menu.</param>
        /// <param name="owner">The control the menu belongs to.</param>
        /// <param name="above">Whether the menu opens above the control (otherwise below).</param>
        /// <param name="alignRight">Whether the menu's right edge is aligned with the control's right edge.</param>
        /// <param name="matchOwnerWidth">Whether a left-aligned menu is at least as wide as the control.</param>
        public static void Show(ContextMenuStrip menu, Control owner, bool above, bool alignRight, bool matchOwnerWidth = true)
        {
            if (menu is null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            if (owner is null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (!alignRight && matchOwnerWidth)
            {
                menu.MinimumSize = new Size(owner.Width, 0);
            }

            // Disposed later through the message queue, so an item's click handler that runs after
            // Closed still finds the menu alive.
            menu.Closed += (sender, e) =>
            {
                if (owner.IsHandleCreated && !owner.IsDisposed)
                {
                    owner.BeginInvoke(new Action(menu.Dispose));
                }
                else
                {
                    menu.Dispose();
                }
            };

            int x = alignRight ? owner.Width : 0;
            int y = above ? 0 : owner.Height;
            ToolStripDropDownDirection direction = above
                ? (alignRight ? ToolStripDropDownDirection.AboveLeft : ToolStripDropDownDirection.AboveRight)
                : (alignRight ? ToolStripDropDownDirection.BelowLeft : ToolStripDropDownDirection.BelowRight);
            menu.Show(owner, new Point(x, y), direction);
        }
    }

    /// <summary>
    /// Draws menus with the current palette: card background, soft hover, accent check mark.
    /// </summary>
    internal sealed class ThemedMenuRenderer : ToolStripRenderer
    {
        private static ThemePalette Palette => UiTheme.Current;

        /// <inheritdoc />
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Palette.CardBack);
        }

        /// <inheritdoc />
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var bounds = new Rectangle(Point.Empty, e.ToolStrip.Size);
            bounds.Width -= 1;
            bounds.Height -= 1;
            e.Graphics.DrawRectangle(UiTheme.Pen(Palette.Border, 1f), bounds);
        }

        /// <inheritdoc />
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            // No separate image margin: the check mark is drawn on the card background.
        }

        /// <inheritdoc />
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = e.ToolStrip.DeviceDpi / 96f;
            var bounds = new RectangleF(2f * scale, 0.5f, e.Item.Width - (4f * scale), e.Item.Height - 1f);
            Drawing.FillRounded(g, UiTheme.Brush(Palette.Hover), bounds, 4f * scale);
        }

        /// <inheritdoc />
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Palette.Text : Palette.SubtleText;
            base.OnRenderItemText(e);
        }

        /// <inheritdoc />
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            float size = Math.Min(r.Width, r.Height) * 0.6f;
            float x = r.Left + ((r.Width - size) / 2f);
            float y = r.Top + ((r.Height - size) / 2f);
            float scale = e.ToolStrip.DeviceDpi / 96f;
            g.DrawLines(UiTheme.Pen(Palette.Accent, 1.5f * scale), new[]
            {
                new PointF(x, y + (size * 0.55f)),
                new PointF(x + (size * 0.38f), y + (size * 0.9f)),
                new PointF(x + size, y + (size * 0.15f)),
            });
        }

        /// <inheritdoc />
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            float scale = e.ToolStrip.DeviceDpi / 96f;
            int y = e.Item.Height / 2;
            int inset = (int)(6f * scale);
            e.Graphics.DrawLine(UiTheme.Pen(Palette.Border, 1f), inset, y, e.Item.Width - inset, y);
        }

        /// <inheritdoc />
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Palette.SubtleText;
            base.OnRenderArrow(e);
        }
    }
}
