using CommunityToolkit.Mvvm.Input;
using OpenKh.Tools.ModsManager.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>The mod list: order is the Build priority, the ticked ones are the enabled mods.</summary>
    public partial class MainViewModel
    {
        private ModViewModel _selectedValue;

        public ObservableCollection<ModViewModel> ModsList { get; } = new();

        public RelayCommand MoveTopCommand { get; private set; }
        public RelayCommand MoveUpCommand { get; private set; }
        public RelayCommand MoveDownCommand { get; private set; }
        public AsyncRelayCommand RemoveModCommand { get; private set; }
        public RelayCommand OpenModFolderCommand { get; private set; }
        public RelayCommand ToggleSelectedCommand { get; private set; }

        public ModViewModel SelectedValue
        {
            get => _selectedValue;
            set
            {
                SetProperty(ref _selectedValue, value);
                OnPropertyChanged(nameof(IsModSelected));
                OnPropertyChanged(nameof(IsModUnselected));
                NotifyModCommands();
            }
        }

        public bool IsModSelected => SelectedValue != null;
        public bool IsModUnselected => SelectedValue == null;

        partial void InitializeMods()
        {
            MoveTopCommand = new RelayCommand(() => Move(0), () => SelectedIndex > 0);
            MoveUpCommand = new RelayCommand(() => Move(SelectedIndex - 1), () => SelectedIndex > 0);
            MoveDownCommand = new RelayCommand(() => Move(SelectedIndex + 1), () => SelectedIndex >= 0 && SelectedIndex < ModsList.Count - 1);
            RemoveModCommand = new AsyncRelayCommand(RemoveSelected, () => IsModSelected);
            OpenModFolderCommand = new RelayCommand(() => Ui.Open(SelectedValue.Path), () => IsModSelected);
            ToggleSelectedCommand = new RelayCommand(() => SelectedValue.Enabled = !SelectedValue.Enabled, () => IsModSelected);
            InitializeInstall();
            InitializeBuild();
        }

        /// <summary>The update check started by the last game change (it runs in the background).</summary>
        public Task UpdatesChecked { get; private set; } = Task.CompletedTask;

        partial void OnGameChangedMods()
        {
            ReloadModsList();
            if (ModsList.Count > 0)
                UpdatesChecked = FetchUpdates();
        }

        public void ReloadModsList()
        {
            ModsList.Clear();
            if (Directory.Exists(ConfigurationService.InstalledModsPath))
            {
                foreach (var model in ModsService.GetMods(ModsService.Mods))
                    ModsList.Add(NewModViewModel(model));
            }
            SelectedValue = null;
        }

        /// <summary>The enabled mods in list order become the game's enabled list.</summary>
        public void ModEnableStateChanged() =>
            ConfigurationService.EnabledMods = ModsList.Where(m => m.Enabled).Select(m => m.Source).ToList();

        private int SelectedIndex => SelectedValue == null ? -1 : ModsList.IndexOf(SelectedValue);

        private void Move(int newIndex)
        {
            var item = SelectedValue;
            ModsList.Move(ModsList.IndexOf(item), newIndex);
            SelectedValue = item;
            ModEnableStateChanged();
        }

        private async Task RemoveSelected()
        {
            var mod = SelectedValue;
            if (!await Ui.AskYesNo($"Do you want to delete the mod '{mod.Source}'?", $"Remove mod {mod.Source}"))
                return;
            await ModsService.CleanModFiles(mod.Path);
            ModsList.Remove(mod);
            SelectedValue = null;
            ModEnableStateChanged();
        }

        private void NotifyModCommands()
        {
            MoveTopCommand?.NotifyCanExecuteChanged();
            MoveUpCommand?.NotifyCanExecuteChanged();
            MoveDownCommand?.NotifyCanExecuteChanged();
            RemoveModCommand?.NotifyCanExecuteChanged();
            OpenModFolderCommand?.NotifyCanExecuteChanged();
            ToggleSelectedCommand?.NotifyCanExecuteChanged();
        }
    }
}
