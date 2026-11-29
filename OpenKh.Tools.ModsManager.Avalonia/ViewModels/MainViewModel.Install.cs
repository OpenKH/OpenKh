using CommunityToolkit.Mvvm.Input;
using OpenKh.Common;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>Installing and updating mods.</summary>
    public partial class MainViewModel
    {
        private bool _isBusy;

        public AsyncRelayCommand AddModCommand { get; private set; }
        public AsyncRelayCommand CheckForModUpdatesCommand { get; private set; }
        public AsyncRelayCommand OpenPresetMenuCommand { get; private set; }

        /// <summary>True while an install, update or Build runs; those commands wait for it.</summary>
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                AddModCommand?.NotifyCanExecuteChanged();
                OnBusyChanged();
            }
        }

        partial void OnBusyChanged();

        private void InitializeInstall()
        {
            AddModCommand = new AsyncRelayCommand(AddMod, () => !IsBusy);
            CheckForModUpdatesCommand = new AsyncRelayCommand(FetchUpdates);
            OpenPresetMenuCommand = new AsyncRelayCommand(() => Ui.ShowDialog(new PresetsViewModel(Ui, this)));
        }

        private async Task AddMod()
        {
            var dialog = new InstallModViewModel(Ui);
            if (!await Ui.ShowDialog(dialog))
                return;

            var name = dialog.RepositoryName;
            var platformUrl = dialog.PlatformURL;
            if (name.Contains('@'))
            {
                var parts = name.Split('@');
                name = parts[0];
                platformUrl = parts[1];
            }
            var progress = new ProgressViewModel("Installing", dialog.IsZipFile ? Path.GetFileName(name) : name);
            IsBusy = true;
            Ui.Show(progress);
            try
            {
                await ModsService.InstallMod(name, dialog.IsZipFile, dialog.IsLuaFile,
                    text => _ = Ui.OnUi(() => progress.ProgressText = text),
                    value => _ = Ui.OnUi(() => progress.ProgressValue = value),
                    platformUrl, dialog.BranchName);

                var repoName = name;
                if (!dialog.IsZipFile && !dialog.IsLuaFile)
                {
                    var nameParts = name.Split('/');
                    if (nameParts.Length == 3)
                        repoName = $"{nameParts[0]}/{nameParts[1]}";
                }
                var actualName = dialog.IsZipFile || dialog.IsLuaFile ? Path.GetFileNameWithoutExtension(name) : repoName;
                var mod = ModsService.GetMods(new[] { actualName }).First();
                if (ModsService.OverwriteMod)
                {
                    var old = ModsList.FirstOrDefault(m => m.Title == mod.Metadata.Title);
                    if (old != null)
                        ModsList.Remove(old);
                    ModsService.OverwriteMod = false;
                }
                var added = NewModViewModel(mod);
                ModsList.Insert(0, added);
                SelectedValue = added;
            }
            catch (Exception ex)
            {
                Log.Warn("Unable to install the mod `{0}`: {1}\n", name, Log.FormatSecondaryLinesWithIndent(ex.ToString(), "  "));
                await Ui.ShowMessage(ex.Message, ErrorHandling.TitleFor(ex));
            }
            finally
            {
                progress.Close();
                IsBusy = false;
            }
        }

        /// <summary>Marks the mods with updates; with Auto Update Mods on, updates them.</summary>
        public async Task FetchUpdates()
        {
            try
            {
                await foreach (var update in ModsService.FetchUpdates())
                {
                    var mod = ModsList.FirstOrDefault(m => m.Source == update.Name);
                    if (mod != null)
                        mod.UpdateCount = update.UpdateCount;
                }
                if (ConfigurationService.AutoUpdateMods)
                {
                    foreach (var mod in ModsList.Where(m => m.UpdateCount > 0).ToList())
                        await ModsService.Update(mod.Source);
                    if (ModsList.Any(m => m.UpdateCount > 0))
                        ReloadModsList();
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Unable to check for mod updates: {0}", ex.Message);
            }
        }

        private async Task UpdateMod(ModViewModel mod)
        {
            var progress = new ProgressViewModel("Updating", mod.Source);
            IsBusy = true;
            Ui.Show(progress);
            try
            {
                await ModsService.Update(mod.Source,
                    text => _ = Ui.OnUi(() => progress.ProgressText = text),
                    value => _ = Ui.OnUi(() => progress.ProgressValue = value));
                var index = ModsList.IndexOf(mod);
                var updated = NewModViewModel(ModsService.GetMods(new[] { mod.Source }).First());
                if (index >= 0)
                    ModsList[index] = updated;
                if (SelectedValue == mod)
                    SelectedValue = updated;
            }
            finally
            {
                progress.Close();
                IsBusy = false;
            }
        }

        private ModViewModel NewModViewModel(Models.ModModel model) =>
            new(model, ModEnableStateChanged, UpdateMod, OpenCollectionSettings);

        private async Task OpenCollectionSettings(ModViewModel mod)
        {
            var settings = new CollectionSettingsViewModel(mod);
            await Ui.ShowDialog(settings);
            settings.Save();
        }
    }
}
