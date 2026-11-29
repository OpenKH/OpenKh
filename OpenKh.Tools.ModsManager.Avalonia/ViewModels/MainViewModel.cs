using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>The main window: game selection, menus, and (in its partial files) the mod list, install, build and run.</summary>
    public partial class MainViewModel : ObservableObject
    {
        // Index of the game selector, as the Windows app: KH2, KH1, BBS, ReCoM, KH3D.
        private static readonly string[] LaunchGames = { "kh2", "kh1", "bbs", "Recom", "kh3d" };

        protected readonly IUiServices Ui;

        public MainViewModel(IUiServices ui)
        {
            Ui = ui;
            OpenLinkCommand = new RelayCommand<string>(url => Ui.Open(url));
            ExitCommand = new RelayCommand(() => Ui.Exit());
            WizardCommand = new AsyncRelayCommand(RunWizard);
            InitializeMods();
        }

        public string Title { get; } =
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "Mods Manager - OpenKH";

        public string CurrentVersion { get; } =
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";

        public string VersionText => "Version: " + CurrentVersion;

        public RelayCommand<string> OpenLinkCommand { get; }
        public RelayCommand ExitCommand { get; }
        public AsyncRelayCommand WizardCommand { get; }

        public int GameIndex
        {
            get => Math.Max(0, Array.IndexOf(LaunchGames, ConfigurationService.LaunchGame));
            set
            {
                if (value < 0 || value >= LaunchGames.Length || LaunchGames[value] == ConfigurationService.LaunchGame)
                    return;
                ConfigurationService.LaunchGame = LaunchGames[value];
                OnPropertyChanged();
                OnGameChanged();
            }
        }

        public bool IsCollection1525Found => !string.IsNullOrEmpty(ConfigurationService.PcReleaseLocation) && Directory.Exists(ConfigurationService.PcReleaseLocation);
        public bool IsCollection28Found => !string.IsNullOrEmpty(ConfigurationService.PcReleaseLocationKH3D) && Directory.Exists(ConfigurationService.PcReleaseLocationKH3D);

        public bool DarkMode
        {
            get => ConfigurationService.DarkMode;
            set
            {
                if (value == ConfigurationService.DarkMode)
                    return;
                ConfigurationService.DarkMode = value;
                App.ApplyTheme(value);
                OnPropertyChanged();
            }
        }

        public bool AutoUpdateMods
        {
            get => ConfigurationService.AutoUpdateMods;
            set
            {
                ConfigurationService.AutoUpdateMods = value;
                OnPropertyChanged();
            }
        }

        /// <summary>After the window opens: the wizard on a new install, else the mods of the last game.</summary>
        public void StartUp()
        {
            OnPropertyChanged(nameof(GameIndex));
            if (ConfigurationService.WizardVersionNumber < 1)
                _ = RunWizard();
            else
                OnGameChanged();
        }

        private async Task RunWizard()
        {
            await Ui.ShowDialog(new SetupWizardViewModel(Ui));
            OnPropertyChanged(nameof(IsPanaceaInstalled));
            OnPropertyChanged(nameof(IsCollection1525Found));
            OnPropertyChanged(nameof(IsCollection28Found));
            OnPropertyChanged(nameof(GameIndex));
            OnGameChanged();
        }

        partial void InitializeMods();
        partial void OnGameChangedMods();

        private void OnGameChanged() => OnGameChangedMods();
    }
}
