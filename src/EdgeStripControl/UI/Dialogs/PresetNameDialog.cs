using System;
using System.Windows.Forms;
using EdgeStripControl.Core.Model;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Resources;

namespace EdgeStripControl.UI.Dialogs
{
    /// <summary>Asks for a preset name: "Save preset" and "Rename preset".</summary>
    internal sealed class PresetNameDialog : ThemedDialog
    {
        private readonly TextField _name;
        private readonly WrapLabel _error;
        private readonly Func<string, bool>? _accept;

        /// <summary>Initializes a new instance of the <see cref="PresetNameDialog"/> class.</summary>
        /// <param name="title">The window title.</param>
        /// <param name="initialName">The name shown at first.</param>
        /// <param name="showHint">Whether to show "Save display parameters." under the field.</param>
        /// <param name="accept">Called with the cleaned name when the user saves; returns whether to close the dialog (for example, after asking whether to replace a preset with the same name).</param>
        public PresetNameDialog(string title, string initialName, bool showHint, Func<string, bool>? accept)
            : base(title)
        {
            _accept = accept;
            Body.Controls.Add(new TextLabel { Text = Strings.SaveName, Subtle = true });

            // At most 32 UTF-16 characters can be typed, so a typed name never exceeds the 32-character
            // limit and the only error left is an empty name.
            _name = new TextField { MaxLength = Preset.MaxNameLength, Text = initialName ?? string.Empty };
            _name.SetAccessibleName(Strings.SaveName);
            _name.TextChanged += (sender, e) => HideError();
            Body.Controls.Add(_name);

            _error = new WrapLabel { Text = Strings.SaveNameRequired, Tone = TextTone.Warning };
            Body.Controls.Add(_error);
            Body.SetShown(_error, false);

            if (showHint)
            {
                Body.Controls.Add(new WrapLabel { Text = Strings.SaveHint, Tone = TextTone.Subtle });
            }

            AddButton(Strings.Cancel, DialogResult.Cancel, primary: false);
            ThemedButton save = AddButton(Strings.Save, DialogResult.OK, primary: true, closes: false);
            save.Click += OnSaveClick;
        }

        /// <summary>Gets the accepted, cleaned name (valid after <c>DialogResult.OK</c>).</summary>
        public string PresetName { get; private set; } = string.Empty;

        /// <inheritdoc />
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _name.FocusAndSelectAll();
        }

        private void OnSaveClick(object? sender, EventArgs e)
        {
            string? cleaned = Preset.NormalizeName(_name.Text);
            if (cleaned is null)
            {
                Body.SetShown(_error, true);
                UpdateLayout();
                _name.FocusAndSelectAll();
                return;
            }

            if (_accept is not null && !_accept(cleaned))
            {
                _name.FocusAndSelectAll();
                return;
            }

            PresetName = cleaned;
            DialogResult = DialogResult.OK;
        }

        private void HideError()
        {
            if (Body.IsShown(_error))
            {
                Body.SetShown(_error, false);
                UpdateLayout();
            }
        }
    }
}
