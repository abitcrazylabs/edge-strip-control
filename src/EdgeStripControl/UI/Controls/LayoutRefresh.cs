using System;
using System.Windows.Forms;

namespace EdgeStripControl.UI.Controls
{
    /// <summary>Lays out a whole control tree again, from the top down.</summary>
    internal static class LayoutRefresh
    {
        /// <summary>Lays out <paramref name="root"/> and then each of its descendants.</summary>
        /// <param name="root">The top of the tree.</param>
        public static void All(Control root)
        {
            if (root is null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            root.PerformLayout();
            foreach (Control child in root.Controls)
            {
                All(child);
            }
        }
    }
}
