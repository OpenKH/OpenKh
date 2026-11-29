using CommunityToolkit.Mvvm.Input;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Services;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>"Presets": save, apply and remove named sets of enabled mods.</summary>
    public class PresetsViewModel : DialogViewModel
    {
        private readonly IUiServices _ui;
        private readonly MainViewModel _main;
        private string _selectedPreset;
        private string _newName;

        public PresetsViewModel(IUiServices ui, MainViewModel main)
        {
            _ui = ui;
            _main = main;
            PresetList = new ObservableCollection<string>(Presets.List());
            SaveCommand = new RelayCommand(Save, () => !string.IsNullOrWhiteSpace(NewName));
            ApplyCommand = new AsyncRelayCommand(Apply, () => SelectedPreset != null);
            RemoveCommand = new AsyncRelayCommand(Remove, () => SelectedPreset != null);
            CloseCommand = new RelayCommand(() => Close(false));
        }

        public ObservableCollection<string> PresetList { get; }

        public string SelectedPreset
        {
            get => _selectedPreset;
            set
            {
                SetProperty(ref _selectedPreset, value);
                ApplyCommand.NotifyCanExecuteChanged();
                RemoveCommand.NotifyCanExecuteChanged();
            }
        }

        public string NewName
        {
            get => _newName;
            set
            {
                SetProperty(ref _newName, value);
                SaveCommand.NotifyCanExecuteChanged();
            }
        }

        public RelayCommand SaveCommand { get; }
        public AsyncRelayCommand ApplyCommand { get; }
        public AsyncRelayCommand RemoveCommand { get; }
        public RelayCommand CloseCommand { get; }

        private void Save()
        {
            var name = Presets.Save(NewName, _main.ModsList.Where(m => m.Enabled).Select(m => m.Source));
            if (!PresetList.Contains(name))
                PresetList.Add(name);
            NewName = "";
        }

        private async Task Apply()
        {
            var mods = Presets.Load(SelectedPreset);
            if (mods == null)
            {
                await _ui.ShowMessage("Cannot find preset", "Error");
                return;
            }
            ConfigurationService.EnabledMods = mods;
            _main.ReloadModsList();
            if (_main.ModsList.Count > 0)
                _ = _main.FetchUpdates();
            Close(true);
        }

        private async Task Remove()
        {
            var name = SelectedPreset;
            if (!await _ui.AskYesNo($"Do you want to remove {name} preset.", "Delete Confirmation"))
                return;
            Presets.Remove(name);
            PresetList.Remove(name);
        }
    }
}
