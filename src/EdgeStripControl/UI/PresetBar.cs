using System;
using System.Globalization;
using System.Windows.Forms;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Services;
using EdgeStripControl.UI.Controls;
using EdgeStripControl.UI.Dialogs;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl.UI
{
    /// <summary>
    /// The preset row of the Display page: "Preset", a drop-down that opens upward, "Save as preset", and "More"
    /// (rename, delete).
    /// </summary>
    internal sealed class PresetBar
    {
        private readonly PresetService _presets;
        private readonly TextLabel _label;
        private readonly DropDownButton _choice;
        private readonly IconButton _save;
        private readonly IconButton _more;
        private readonly ToolTip _toolTip;

        /// <summary>Initializes a new instance of the <see cref="PresetBar"/> class.</summary>
        /// <param name="presets">The preset service.</param>
        /// <param name="toolTip">Shows the tooltips of the icon buttons.</param>
        public PresetBar(PresetService presets, ToolTip toolTip)
        {
            _presets = presets ?? throw new ArgumentNullException(nameof(presets));
            _toolTip = toolTip ?? throw new ArgumentNullException(nameof(toolTip));
            _label = new TextLabel { Subtle = true };
            _choice = new DropDownButton { OpenUp = true, MenuMatchesWidth = false, FillMenu = FillPresetMenu };
            _save = new IconButton { Glyph = IconButton.SaveGlyph };
            _save.Click += OnSaveClick;
            _more = new IconButton { Glyph = IconButton.MoreGlyph };
            _more.Click += OnMoreClick;
            ApplyTexts();

            Row = new FormRow();
            Row.Add(_label);
            Row.Add(_choice, fill: true);
            Row.Add(_save);
            Row.Add(_more);
        }

        /// <summary>Gets the row control to place on the page.</summary>
        public FormRow Row { get; }

        /// <summary>
        /// Shows the texts of the current language (also called after the language changed).
        /// </summary>
        public void ApplyTexts()
        {
            _label.Text = Strings.Preset;
            _choice.AccessibleName = Strings.Preset;
            _save.AccessibleName = Strings.PresetSaveTooltip;
            _more.AccessibleName = Strings.PresetMoreTooltip;
            _toolTip.SetToolTip(_save, Strings.PresetSaveTooltip);
            _toolTip.SetToolTip(_more, Strings.PresetMoreTooltip);
        }

        /// <summary>
        /// Shows the current preset name and enables the buttons when a device is ready.
        /// </summary>
        /// <param name="ready">Whether the device can be adjusted.</param>
        public void Refresh(bool ready)
        {
            _choice.Text = NameOf(_presets.Shown());
            _choice.Enabled = ready;
            _save.Enabled = ready;
            _more.Enabled = ready;
        }

        /// <summary>
        /// Returns the name shown for a preset: the user's name, "My initial values", the built-in name in the
        /// current language, or "Custom" for <see langword="null"/>.
        /// </summary>
        /// <param name="preset">The preset, or <see langword="null"/>.</param>
        /// <returns>The name.</returns>
        public static string NameOf(Preset? preset)
        {
            if (preset is null)
            {
                return Strings.PresetCustom;
            }

            return preset.Kind switch
            {
                PresetKind.User => preset.Name ?? string.Empty,
                PresetKind.Initial => Strings.PresetInitial,
                _ => BuiltInName(preset.Id),
            };
        }

        private static string BuiltInName(string id)
        {
            // Built-in names are looked up by their fixed ID.
            return id switch
            {
                BuiltInPresets.VividId => Strings.PresetNameVivid,
                BuiltInPresets.CinemaId => Strings.PresetNameCinema,
                BuiltInPresets.OfficeId => Strings.PresetNameOffice,
                BuiltInPresets.LowBlueId => Strings.PresetNameLowBlue,
                BuiltInPresets.EveningId => Strings.PresetNameEvening,
                BuiltInPresets.CoolId => Strings.PresetNameCool,
                BuiltInPresets.LowLightId => Strings.PresetNameLowLight,
                _ => Strings.PresetNameDefault,
            };
        }

        private void FillPresetMenu(ContextMenuStrip menu)
        {
            Preset? shown = _presets.Shown();
            foreach (Preset preset in _presets.BuiltIns)
            {
                AddPreset(menu, preset, shown);
            }

            if (_presets.UserPresets.Count > 0)
            {
                ThemedMenu.AddSeparator(menu);
                foreach (Preset preset in _presets.UserPresets)
                {
                    AddPreset(menu, preset, shown);
                }
            }

            Preset? initial = _presets.Initial;
            if (initial is not null)
            {
                ThemedMenu.AddSeparator(menu);
                AddPreset(menu, initial, shown);
            }
        }

        private void AddPreset(ContextMenuStrip menu, Preset preset, Preset? shown)
        {
            bool isShown = shown is not null && string.Equals(shown.Id, preset.Id, StringComparison.Ordinal);
            ThemedMenu.AddItem(menu, NameOf(preset), isShown, true, (sender, e) => _presets.Choose(preset));
        }

        private void OnSaveClick(object? sender, EventArgs e)
        {
            IWin32Window? owner = Row.FindForm();
            if (_presets.IsFull)
            {
                InfoDialog.ShowMessage(owner, Strings.SaveTitle, string.Format(CultureInfo.CurrentCulture, Strings.PresetLimit, AppSettings.MaxUserPresets));
                return;
            }

            Preset? shown = _presets.Shown();
            string initialName = shown is not null && shown.Kind == PresetKind.User ? (shown.Name ?? string.Empty) : string.Empty;
            using (var dialog = new PresetNameDialog(Strings.SaveTitle, initialName, showHint: true, accept: name => ConfirmReplace(name, null)))
            {
                if (dialog.ShowDialogOver(owner) == DialogResult.OK)
                {
                    _presets.SaveShown(dialog.PresetName);
                }
            }
        }

        private void OnMoreClick(object? sender, EventArgs e)
        {
            Preset? shown = _presets.Shown();
            bool editable = shown is not null && shown.IsEditable;
            ContextMenuStrip menu = ThemedMenu.Create(_more);
            if (shown is not null && shown.Kind == PresetKind.BuiltIn)
            {
                ThemedMenu.AddItem(menu, Strings.PresetBuiltInLocked, false, false, null);
                ThemedMenu.AddSeparator(menu);
            }

            ThemedMenu.AddItem(menu, Strings.PresetRename, false, editable, (s, args) => Rename(shown!));
            ThemedMenu.AddItem(menu, Strings.PresetDelete, false, editable, (s, args) => Delete(shown!));
            ThemedMenu.Show(menu, _more, above: true, alignRight: true);
        }

        private void Rename(Preset preset)
        {
            IWin32Window? owner = Row.FindForm();
            using (var dialog = new PresetNameDialog(Strings.RenameTitle, preset.Name ?? string.Empty, showHint: false, accept: name => ConfirmReplace(name, preset.Id)))
            {
                if (dialog.ShowDialogOver(owner) == DialogResult.OK)
                {
                    _presets.Rename(preset.Id, dialog.PresetName);
                }
            }
        }

        private void Delete(Preset preset)
        {
            string question = string.Format(CultureInfo.CurrentCulture, Strings.DeleteConfirm, preset.Name);
            if (ConfirmDialog.Ask(Row.FindForm(), Strings.PresetDelete, question, Strings.PresetDelete))
            {
                _presets.Delete(preset.Id);
            }
        }

        /// <summary>Asks whether to replace another user preset that has the same name.</summary>
        /// <param name="name">The cleaned name.</param>
        /// <param name="ownId">The ID of the preset being renamed, or <see langword="null"/> when saving.</param>
        /// <returns><see langword="true"/> if there is no other preset with that name or the user confirmed.</returns>
        private bool ConfirmReplace(string name, string? ownId)
        {
            Preset? other = _presets.FindByName(name);
            if (other is null || string.Equals(other.Id, ownId, StringComparison.Ordinal))
            {
                return true;
            }

            // Owned by the active (name) dialog, so it appears on top of it.
            string question = string.Format(CultureInfo.CurrentCulture, Strings.SaveReplace, other.Name);
            return ConfirmDialog.Ask(Form.ActiveForm, Strings.SaveTitle, question, Strings.Replace);
        }
    }
}
