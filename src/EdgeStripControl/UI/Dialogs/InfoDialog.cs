using System.Windows.Forms;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>
    /// A message with a single "OK" button (for example, the preset list is full).
    /// </summary>
    internal sealed class InfoDialog : ThemedDialog
    {
        /// <summary>Initializes a new instance of the <see cref="InfoDialog"/> class.</summary>
        /// <param name="title">The window title.</param>
        /// <param name="message">The message.</param>
        public InfoDialog(string title, string message)
            : base(title)
        {
            Body.Controls.Add(new WrapLabel { Text = message ?? string.Empty });

            // OK both confirms and cancels, so Enter and Esc close the dialog.
            ThemedButton ok = AddButton(Strings.Ok, DialogResult.OK, primary: true);
            CancelButton = ok;
        }

        /// <summary>
        /// Shows the message and waits until it is closed.
        /// </summary>
        /// <param name="owner">The window the dialog belongs to.</param>
        /// <param name="title">The window title.</param>
        /// <param name="message">The message.</param>
        public static void ShowMessage(IWin32Window? owner, string title, string message)
        {
            using (var dialog = new InfoDialog(title, message))
            {
                dialog.ShowDialogOver(owner);
            }
        }
    }
}
