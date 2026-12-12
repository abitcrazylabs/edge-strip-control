using System.Windows.Forms;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>A question with "Cancel" and one confirming button (delete a preset, replace a preset).</summary>
    internal sealed class ConfirmDialog : ThemedDialog
    {
        /// <summary>Initializes a new instance of the <see cref="ConfirmDialog"/> class.</summary>
        /// <param name="title">The window title.</param>
        /// <param name="question">The question.</param>
        /// <param name="confirmText">The text of the confirming (primary) button.</param>
        public ConfirmDialog(string title, string question, string confirmText)
            : base(title)
        {
            Body.Controls.Add(new WrapLabel { Text = question ?? string.Empty });
            AddButton(Strings.Cancel, DialogResult.Cancel, primary: false);
            AddButton(confirmText ?? string.Empty, DialogResult.OK, primary: true);
        }

        /// <summary>Shows the question and returns whether the user confirmed.</summary>
        /// <param name="owner">The window the dialog belongs to.</param>
        /// <param name="title">The window title.</param>
        /// <param name="question">The question.</param>
        /// <param name="confirmText">The text of the confirming button.</param>
        /// <returns><see langword="true"/> if confirmed.</returns>
        public static bool Ask(IWin32Window? owner, string title, string question, string confirmText)
        {
            using (var dialog = new ConfirmDialog(title, question, confirmText))
            {
                return dialog.ShowDialogOver(owner) == DialogResult.OK;
            }
        }
    }
}
