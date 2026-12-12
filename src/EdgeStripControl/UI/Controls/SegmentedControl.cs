using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>A row of equally wide segments of which one is selected (tabs, theme choice).</summary>
    internal sealed class SegmentedControl : ThemedControl, IContentWidth
    {
        private const int ControlHeight = 24;
        private const int Inset = 2;
        // Room on each side of a segment text, in logical units, beyond the margin TextRenderer adds.
        private const int CellPadding = 2;
        private const float CellGap = 2f;

        private readonly List<string> _items = new List<string>();
        private int _selectedIndex;
        private int _hoverIndex = -1;

        /// <summary>Initializes a new instance of the <see cref="SegmentedControl"/> class.</summary>
        public SegmentedControl()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.PageTabList;
        }

        /// <summary>
        /// Raised when the user selects another segment.
        /// </summary>
        public event EventHandler? UserSelectionChanged;

        /// <summary>Gets or sets the index of the selected segment.</summary>
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int index = _items.Count == 0 ? 0 : Math.Max(0, Math.Min(_items.Count - 1, value));
                if (index != _selectedIndex)
                {
                    _selectedIndex = index;
                    Invalidate();
                    AccessibilityNotifyClients(AccessibleEvents.Selection, -1);
                }
            }
        }

        /// <summary>
        /// Replaces the segment texts, keeping the selection index.
        /// </summary>
        /// <param name="items">The texts.</param>
        public void SetItems(params string[] items)
        {
            _items.Clear();
            _items.AddRange(items ?? new string[0]);
            AccessibleName = string.Join(", ", _items);
            SelectedIndex = _selectedIndex;
            Invalidate();
        }

        /// <inheritdoc />
        public int MinimumContentWidth()
        {
            if (_items.Count == 0)
            {
                return 0;
            }

            int widest = 0;
            foreach (string item in _items)
            {
                widest = Math.Max(widest, MeasurePaddedLine(item, Font));
            }

            // The segments are equally wide (CellBounds), so each one needs the width of the widest text.
            float cells = (widest + PxF(CellPadding * 2)) * _items.Count;
            float chrome = (PxF(Inset) * 2f) + (PxF(CellGap) * (_items.Count - 1));
            return (int)Math.Ceiling(cells + chrome);
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(proposedSize.Width, Px(ControlHeight));
        }

        /// <inheritdoc />
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Left || key == Keys.Right || base.IsInputKey(keyData);
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left)
            {
                SelectByUser(_selectedIndex - 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                SelectByUser(_selectedIndex + 1);
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = IndexAt(e.X);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                Invalidate();
            }
        }

        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                SelectByUser(IndexAt(e.X));
            }
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette;
            var outer = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Drawing.FillRounded(g, UiTheme.Brush(p.FieldBack), outer, PxF(5f));
            Drawing.DrawRounded(g, UiTheme.Pen(p.Border, 1f), outer, PxF(5f));
            if (_items.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _items.Count; i++)
            {
                RectangleF cell = CellBounds(i);
                Color back = p.FieldBack;
                Color text = p.SubtleText;
                if (i == _selectedIndex)
                {
                    back = p.SelectedBack;
                    text = p.SelectedText;
                }
                else if (i == _hoverIndex && Enabled)
                {
                    back = p.Hover;
                }

                if (!Enabled)
                {
                    text = ThemePalette.Blend(text, back, 0.5f);
                }

                if (back != p.FieldBack)
                {
                    Drawing.FillRounded(g, UiTheme.Brush(back), cell, PxF(3f));
                }

                TextRenderer.DrawText(g, _items[i], Font, Rectangle.Round(cell), text, back, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (i == _selectedIndex)
                {
                    DrawFocus(g, cell, 3f);
                }
            }
        }

        private RectangleF CellBounds(int index)
        {
            float inset = PxF(Inset);
            float gap = PxF(CellGap);
            float width = (Width - (inset * 2f) - (gap * (_items.Count - 1))) / _items.Count;
            return new RectangleF(inset + (index * (width + gap)), inset, width, Height - (inset * 2f));
        }

        private int IndexAt(int x)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                RectangleF cell = CellBounds(i);
                if (x >= cell.Left && x < cell.Right)
                {
                    return i;
                }
            }

            return -1;
        }

        private void SelectByUser(int index)
        {
            if (!Enabled || index < 0 || index >= _items.Count || index == _selectedIndex)
            {
                return;
            }

            SelectedIndex = index;
            UserSelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
