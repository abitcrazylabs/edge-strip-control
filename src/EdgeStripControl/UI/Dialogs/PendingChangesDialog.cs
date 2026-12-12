using System.Windows.Forms;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>
    /// Asked when the main window closes (or the application quits) with changes that are not applied in manual mode.
    /// </summary>
    internal sealed class PendingChangesDialog : ThemedDialog
    {
        /// <summary>Initializes a new instance of the <see cref="PendingChangesDialog"/> class.</summary>
        /// <param name="changes">The values that would be written, for example "Brightness 20 → 32 · Red 150 → 140".</param>
        public PendingChangesDialog(string changes)
            : base(Strings.PendingTitle)
        {
            Body.Controls.Add(new WrapLabel { Text = Strings.PendingText });
            Body.Controls.Add(new WrapLabel { Text = changes ?? string.Empty, Tone = TextTone.Subtle });
            AddButton(Strings.Cancel, DialogResult.Cancel, primary: false);
            AddButton(Strings.Discard, DialogResult.No, primary: false);
            AddButton(Strings.Apply, DialogResult.Yes, primary: true);
        }
    }
}
