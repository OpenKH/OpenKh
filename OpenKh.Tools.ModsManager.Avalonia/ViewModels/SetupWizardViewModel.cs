using CommunityToolkit.Mvvm.Input;
using OpenKh.Common;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    public enum WizardPage { GameEdition, Panacea, LuaBackend, GameData, Last }

    /// <summary>
    /// The set-up wizard for the PC (Steam) games, with the Windows app's pages and texts: game edition and
    /// folders, Panacea, Lua Backend, game data, done. Settings are saved as they change, as in the Windows app.
    /// </summary>
    public class SetupWizardViewModel : DialogViewModel
    {
        private static readonly WizardPage[] Order =
            { WizardPage.GameEdition, WizardPage.Panacea, WizardPage.LuaBackend, WizardPage.GameData, WizardPage.Last };

        private readonly IUiServices _ui;
        private WizardPage _page = WizardPage.GameEdition;
        private int _gameCollection;
        private bool _isExtracting;
        private bool _isExtractionComplete;
        private double _extractionProgress;
        private CancellationTokenSource _abort = new();
        private readonly HashSet<string> _luaGames = new();

        public SetupWizardViewModel(IUiServices ui)
        {
            _ui = ui;
            NextCommand = new RelayCommand(() => GoTo(+1), () => CanGoNext);
            BackCommand = new RelayCommand(() => GoTo(-1), () => Page != WizardPage.GameEdition && !IsExtracting);
            FinishCommand = new RelayCommand(Finish);
            CancelCommand = new RelayCommand(() => { Cancel(); Close(false); });
            DetectInstallsCommand = new AsyncRelayCommand(DetectInstalls);
            SelectPcReleaseCommand = new AsyncRelayCommand(async () => PcReleaseLocation = await _ui.PickFolder("Folder location of the PC release of 1.5+2.5") ?? PcReleaseLocation);
            SelectPcRelease28Command = new AsyncRelayCommand(async () => PcReleaseLocationKH3D = await _ui.PickFolder("Folder location of the PC release of 2.8") ?? PcReleaseLocationKH3D);
            SelectGameDataLocationCommand = new AsyncRelayCommand(async () => GameDataLocation = await _ui.PickFolder("Extraction folder location") ?? GameDataLocation);
            InstallPanaceaCommand = new AsyncRelayCommand(InstallPanacea);
            RemovePanaceaCommand = new AsyncRelayCommand(RemovePanacea);
            InstallLuaBackendCommand = new AsyncRelayCommand(() => SetUpLuaBackend(reconfigure: false));
            ConfigureLuaBackendCommand = new AsyncRelayCommand(() => SetUpLuaBackend(reconfigure: true));
            RemoveLuaBackendCommand = new AsyncRelayCommand(RemoveLuaBackend);
            ExtractGameDataCommand = new AsyncRelayCommand(ExtractGameData, () => !IsExtracting);
        }

        // Replaced by tests.
        public Func<IEnumerable<string>> SteamRoots { get; set; } = SteamLibrary.SteamRoots;
        public string PanaceaSourceDir { get; set; } = AppContext.BaseDirectory;
        public Func<string, Action<float>, Func<Exception, Task<bool>>, CancellationToken, Task> Extractor { get; set; }

        public RelayCommand NextCommand { get; }
        public RelayCommand BackCommand { get; }
        public RelayCommand FinishCommand { get; }
        public RelayCommand CancelCommand { get; }
        public AsyncRelayCommand DetectInstallsCommand { get; }
        public AsyncRelayCommand SelectPcReleaseCommand { get; }
        public AsyncRelayCommand SelectPcRelease28Command { get; }
        public AsyncRelayCommand SelectGameDataLocationCommand { get; }
        public AsyncRelayCommand InstallPanaceaCommand { get; }
        public AsyncRelayCommand RemovePanaceaCommand { get; }
        public AsyncRelayCommand InstallLuaBackendCommand { get; }
        public AsyncRelayCommand ConfigureLuaBackendCommand { get; }
        public AsyncRelayCommand RemoveLuaBackendCommand { get; }
        public AsyncRelayCommand ExtractGameDataCommand { get; }

        public string Title => "Set-up wizard | Mods Manager - OpenKH";

        // ---- Pages

        public WizardPage Page
        {
            get => _page;
            private set
            {
                SetProperty(ref _page, value);
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(PageDescription));
                foreach (var name in new[] { nameof(IsGameEditionPage), nameof(IsPanaceaPage), nameof(IsLuaBackendPage), nameof(IsGameDataPage), nameof(IsLastPage) })
                    OnPropertyChanged(name);
                RefreshCommands();
                if (value is WizardPage.Panacea or WizardPage.LuaBackend)
                    RefreshInstallState();
            }
        }

        public bool IsGameEditionPage => Page == WizardPage.GameEdition;
        public bool IsPanaceaPage => Page == WizardPage.Panacea;
        public bool IsLuaBackendPage => Page == WizardPage.LuaBackend;
        public bool IsGameDataPage => Page == WizardPage.GameData;
        public bool IsLastPage => Page == WizardPage.Last;

        public string PageTitle => Page switch
        {
            WizardPage.GameEdition => "Game edition",
            WizardPage.Panacea => "Install OpenKH Panacea (Optional and Experimental)",
            WizardPage.LuaBackend => "Install Lua Backend",
            WizardPage.GameData => "Set Game Data Location",
            _ => "You're set!",
        };

        public string PageDescription => Page switch
        {
            WizardPage.GameEdition => "Selected the preferred edition to launch the game",
            WizardPage.Panacea => "Install automatic mod loading support into the game's folder.",
            WizardPage.LuaBackend => "Lua Backend allows you to use Lua Scripts with the PC version of Kingdom Hearts.",
            WizardPage.GameData => "It might be necessary to extract game's data.",
            _ => "You successfully configured OpenKH Mods Manager. Have fun with all the amazing mods that the community has to offer!",
        };

        private bool CanGoNext => Page switch
        {
            WizardPage.GameEdition => IsGameSelected,
            WizardPage.GameData => IsGameDataFound && !IsExtracting,
            WizardPage.Last => false,
            _ => true,
        };

        private void GoTo(int step) => Page = Order[Array.IndexOf(Order, Page) + step];

        private void RefreshCommands()
        {
            NextCommand.NotifyCanExecuteChanged();
            BackCommand.NotifyCanExecuteChanged();
            ExtractGameDataCommand.NotifyCanExecuteChanged();
        }

        private void Finish()
        {
            ConfigurationService.GameEdition = 2; // PC release
            ConfigurationService.WizardVersionNumber = 1;
            Close(true);
        }

        /// <summary>Stops a running extraction (the window was closed or cancelled).</summary>
        public void Cancel() => _abort.Cancel();

        // ---- Game edition

        /// <summary>0 Global ("en"), 1 Japanese ("jp").</summary>
        public int LanguageIndex
        {
            get => ConfigurationService.PcReleaseLanguage == "jp" ? 1 : 0;
            set
            {
                ConfigurationService.PcReleaseLanguage = value == 1 ? "jp" : "en";
                OnPropertyChanged();
            }
        }

        /// <summary>0 Steam, 1 Other (the Epic Games Store is not offered here).</summary>
        public int LauncherIndex
        {
            get => ConfigurationService.PCVersion == "Other" ? 1 : 0;
            set
            {
                ConfigurationService.PCVersion = value == 1 ? "Other" : "Steam";
                OnPropertyChanged();
            }
        }

        public string PcReleaseLocation
        {
            get => ConfigurationService.PcReleaseLocation;
            set
            {
                ConfigurationService.PcReleaseLocation = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                OnFoldersChanged();
            }
        }

        public string PcReleaseLocationKH3D
        {
            get => ConfigurationService.PcReleaseLocationKH3D;
            set
            {
                ConfigurationService.PcReleaseLocationKH3D = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                OnFoldersChanged();
            }
        }

        private static bool IsGameFolder(string folder) =>
            !string.IsNullOrEmpty(folder) && Directory.Exists(folder) &&
            (File.Exists(Path.Combine(folder, "steam_api64.dll")) || File.Exists(Path.Combine(folder, "EOSSDK-Win64-Shipping.dll")));

        public bool Has1525 => IsGameFolder(PcReleaseLocation);
        public bool Has28 => IsGameFolder(PcReleaseLocationKH3D);
        public bool IsGameSelected => Has1525 || Has28;

        private void OnFoldersChanged()
        {
            foreach (var name in new[] { nameof(PcReleaseLocation), nameof(PcReleaseLocationKH3D), nameof(Has1525), nameof(Has28), nameof(IsGameSelected) })
                OnPropertyChanged(name);
            if (!Has1525 && Has28)
                GameCollection = 1;
            RefreshCommands();
            RefreshInstallState();
        }

        private async Task DetectInstalls()
        {
            if (ConfigurationService.PCVersion != "Steam")
            {
                await _ui.ShowMessage("Launcher \"Other\" does not support auto detect game installation. If you wish to use this feature select either EGS or Steam on the dropdown above", "Unsupported");
                return;
            }
            var roots = SteamRoots().ToList();
            if (roots.Count == 0)
            {
                await _ui.ShowMessage("No Game Install Locations Found\nPlease Manually Browse To Your Game Install Directory", "Failure");
                return;
            }
            string kh1525, kh28;
            try
            {
                (kh1525, kh28) = SteamLibrary.FindGames(roots);
            }
            catch (Exception ex)
            {
                await _ui.ShowMessage(ex.Message + "\nPlease Manually Browse To Your Game Install Directory", "Failure");
                return;
            }
            if (kh1525 != null)
                PcReleaseLocation = kh1525;
            if (kh28 != null)
                PcReleaseLocationKH3D = kh28;
            var (text, title) = SteamLibrary.DetectionReport(kh1525, kh28);
            await _ui.ShowMessage(text, title);
        }

        // ---- Panacea and Lua Backend (for the chosen collection)

        /// <summary>0 KINGDOM HEARTS HD 1.5+2.5 ReMIX, 1 KINGDOM HEARTS HD 2.8 Final Chapter Prologue.</summary>
        public int GameCollection
        {
            get => _gameCollection;
            set
            {
                SetProperty(ref _gameCollection, value);
                OnPropertyChanged(nameof(IsCollection1525));
                OnPropertyChanged(nameof(IsCollection28));
                RefreshInstallState();
            }
        }

        public bool IsCollection1525 => GameCollection == 0;
        public bool IsCollection28 => GameCollection == 1;

        private string CollectionFolder => GameCollection == 0 ? PcReleaseLocation : PcReleaseLocationKH3D;
        private string CollectionAppId => GameCollection == 0 ? SteamLibrary.Kh1525AppId : SteamLibrary.Kh28AppId;
        private bool HasCollectionFolder => !string.IsNullOrEmpty(CollectionFolder) && Directory.Exists(CollectionFolder);

        public bool IsPanaceaInstalled { get; private set; }
        public bool IsPanaceaNotInstalled => !IsPanaceaInstalled;
        public bool IsLuaBackendInstalled { get; private set; }
        public bool IsLuaBackendNotInstalled => !IsLuaBackendInstalled;
        public bool IsProtonOptionMissing { get; private set; }
        public bool IsProtonOptionSet => IsPanaceaInstalled && !IsProtonOptionMissing && !OperatingSystem.IsWindows();
        public string NeededLaunchOption => SteamLibrary.NeededLaunchOption(PanaceaInstaller.ProxyName(OperatingSystem.IsWindows()));

        /// <summary>Re-reads what is installed in the chosen collection's folder.</summary>
        public void RefreshInstallState()
        {
            IsPanaceaInstalled = HasCollectionFolder &&
                PanaceaInstaller.IsInstalled(CollectionFolder, Path.Combine(PanaceaSourceDir, PanaceaInstaller.DllName));
            if (HasCollectionFolder)
                ConfigurationService.PanaceaInstalled = IsPanaceaInstalled;
            IsLuaBackendInstalled = HasCollectionFolder && LuaBackendInstaller.IsInstalled(CollectionFolder);
            IsProtonOptionMissing = IsPanaceaInstalled && !OperatingSystem.IsWindows() &&
                !SteamLibrary.LoadsProxy(SteamLibrary.LaunchOptions(SteamRoots(), CollectionAppId), PanaceaInstaller.ProxyName(false));
            foreach (var name in new[] { nameof(IsPanaceaInstalled), nameof(IsPanaceaNotInstalled), nameof(IsLuaBackendInstalled),
                nameof(IsLuaBackendNotInstalled), nameof(IsProtonOptionMissing), nameof(IsProtonOptionSet) })
                OnPropertyChanged(name);
        }

        private Task InvalidCollectionMessage(string action) => _ui.ShowMessage(
            $"At least one filepath is invalid check you selected a correct filepath for the collection you are trying to {action}.", "Error");

        private async Task InstallPanacea()
        {
            if (!HasCollectionFolder)
            {
                await InvalidCollectionMessage("install panacea for");
                return;
            }
            try
            {
                PanaceaInstaller.Install(CollectionFolder, PanaceaSourceDir, OperatingSystem.IsWindows());
                PanaceaInstaller.WriteInitialSettings(new[] { PcReleaseLocation, PcReleaseLocationKH3D },
                    PanaceaSettings.ModPathFor(ConfigurationService.CompiledModPath));
            }
            catch (PanaceaDependencyMissingException)
            {
                await _ui.ShowMessage("Missing panacea dependencies. Unable to fully install panacea.", "Extraction error");
            }
            catch (Exception ex)
            {
                await _ui.ShowMessage(ex.Message, "Error");
            }
            RefreshInstallState();
        }

        private async Task RemovePanacea()
        {
            if (!HasCollectionFolder)
            {
                await InvalidCollectionMessage("uninstall panacea for");
                return;
            }
            try
            {
                PanaceaInstaller.Remove(CollectionFolder);
            }
            catch (Exception ex)
            {
                await _ui.ShowMessage(ex.Message, "Error");
            }
            RefreshInstallState();
            ConfigurationService.PanaceaInstalled = false;
        }

        public bool LuaKh1 { get => Lua("kh1"); set => SetLua("kh1", value); }
        public bool LuaKh2 { get => Lua("kh2"); set => SetLua("kh2", value); }
        public bool LuaBbs { get => Lua("bbs"); set => SetLua("bbs", value); }
        public bool LuaRecom { get => Lua("Recom"); set => SetLua("Recom", value); }
        public bool LuaKh3d { get => Lua("kh3d"); set => SetLua("kh3d", value); }

        private bool Lua(string folder) => _luaGames.Contains(folder);

        private void SetLua(string folder, bool value)
        {
            if (value)
                _luaGames.Add(folder);
            else
                _luaGames.Remove(folder);
        }

        private async Task SetUpLuaBackend(bool reconfigure)
        {
            if (!HasCollectionFolder)
            {
                await InvalidCollectionMessage((reconfigure ? "configure" : "install") + " Lua Backend for");
                return;
            }
            try
            {
                if (!reconfigure)
                {
                    var extracted = await LuaBackendInstaller.DownloadAsync(Path.GetTempPath());
                    LuaBackendInstaller.Place(extracted, CollectionFolder);
                    Directory.Delete(extracted, true);
                }
                var tomlPath = Path.Combine(CollectionFolder, LuaBackendInstaller.TomlName);
                if (File.Exists(tomlPath))
                {
                    // The question is asked before the edit, on the UI thread, for each game that already has a path.
                    var toml = File.ReadAllText(tomlPath);
                    var answers = new Dictionary<string, bool>();
                    foreach (var game in LuaBackendToml.Games.Where(g => _luaGames.Contains(g.Folder) && LuaBackendToml.HasOpenkhPath(LuaBackendToml.Normalize(toml), g.Folder)))
                        answers[game.Display] = !reconfigure || await _ui.AskYesNo(LuaBackendToml.AlreadyConfiguredQuestion(game.Display), "Warning");
                    toml = LuaBackendToml.Configure(toml, _luaGames, GameCollection == 1, reconfigure, ConfigurationService.CompiledModPath,
                        display => answers.TryGetValue(display, out var yes) && yes, ConfigurationService.PCVersion == "Steam");
                    File.WriteAllText(tomlPath, toml);
                }
            }
            catch (LuaBackendArchiveException ex)
            {
                await _ui.ShowMessage(ex.Message, "Run error");
            }
            catch (Exception ex)
            {
                await _ui.ShowMessage(ex.Message, "Error");
            }
            RefreshInstallState();
        }

        private async Task RemoveLuaBackend()
        {
            if (!HasCollectionFolder)
            {
                await InvalidCollectionMessage("uninstall Lua Backend for");
                return;
            }
            LuaBackendInstaller.Remove(CollectionFolder);
            RefreshInstallState();
        }

        // ---- Game data

        public string GameDataLocation
        {
            get => ConfigurationService.GameDataLocation;
            set
            {
                ConfigurationService.GameDataLocation = value;
                OnPropertyChanged();
                OnGameDataChanged();
            }
        }

        public bool ExtractKh1 { get => ConfigurationService.Extractkh1; set => ConfigurationService.Extractkh1 = value; }
        public bool ExtractKh2 { get => ConfigurationService.Extractkh2; set => ConfigurationService.Extractkh2 = value; }
        public bool ExtractBbs { get => ConfigurationService.Extractbbs; set => ConfigurationService.Extractbbs = value; }
        public bool ExtractRecom { get => ConfigurationService.Extractrecom; set => ConfigurationService.Extractrecom = value; }
        public bool ExtractKh3d { get => ConfigurationService.Extractkh3d; set => ConfigurationService.Extractkh3d = value; }

        public bool SkipRemastered
        {
            get => ConfigurationService.SkipRemastered;
            set => ConfigurationService.SkipRemastered = value;
        }

        private bool _overrideGameDataFound;

        /// <summary>"Skip Game Extraction": only Lua scripts will work.</summary>
        public bool OverrideGameDataFound
        {
            get => _overrideGameDataFound;
            set
            {
                SetProperty(ref _overrideGameDataFound, value);
                OnGameDataChanged();
            }
        }

        public bool IsGameDataFound => OverrideGameDataFound || GameService.IsPcGameDataFound(GameDataLocation);
        public bool IsGameDataNotFound => !IsGameDataFound;

        public bool IsExtracting
        {
            get => _isExtracting;
            private set
            {
                SetProperty(ref _isExtracting, value);
                OnPropertyChanged(nameof(IsNotExtracting));
                RefreshCommands();
            }
        }

        public bool IsNotExtracting => !IsExtracting;

        public bool IsExtractionComplete
        {
            get => _isExtractionComplete;
            private set => SetProperty(ref _isExtractionComplete, value);
        }

        public double ExtractionProgress
        {
            get => _extractionProgress;
            private set => SetProperty(ref _extractionProgress, value);
        }

        private void OnGameDataChanged()
        {
            OnPropertyChanged(nameof(IsGameDataFound));
            OnPropertyChanged(nameof(IsGameDataNotFound));
            RefreshCommands();
        }

        private async Task ExtractGameData()
        {
            // As the Windows app: only games of the collections that are set up.
            if (!Has1525)
                ExtractKh1 = ExtractKh2 = ExtractBbs = ExtractRecom = false;
            if (!Has28)
                ExtractKh3d = false;

            _abort = new CancellationTokenSource();
            IsExtractionComplete = false;
            ExtractionProgress = 0;
            IsExtracting = true;
            try
            {
                while (true)
                {
                    try
                    {
                        await (Extractor ?? ExtractPc)(GameDataLocation,
                            value => _ = _ui.OnUi(() => ExtractionProgress = value),
                            async ex => await _ui.AskYesNo(ex.Message + "\n\nWould you like to retry again?", "An Exception was Caught!"),
                            _abort.Token);
                        IsExtractionComplete = !_abort.IsCancellationRequested;
                        break;
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (GameDataExtractionService.BadConfigurationException ex)
                    {
                        await _ui.ShowMessage(ex.Message, "Extraction error");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Log.Warn("Extraction failed: {0}", ex.Message);
                        if (!await _ui.AskYesNo(ex.Message + "\n\nWould you like to try again?", "An Exception was Caught!"))
                            break;
                    }
                }
            }
            finally
            {
                IsExtracting = false;
                OnGameDataChanged();
            }
        }

        private Task ExtractPc(string location, Action<float> progress, Func<Exception, Task<bool>> retry, CancellationToken token)
        {
            var langFolder = ConfigurationService.PCVersion == "Steam" ? "dt" : ConfigurationService.PcReleaseLanguage == "jp" ? "jp" : "en";
            return new GameDataExtractionService().ExtractKhPcEditionAsync(
                gameDataLocation: location,
                onProgress: progress,
                getKhFilePath: file => Path.Combine(PcReleaseLocation, "Image", langFolder, file),
                getKh3dFilePath: file => Path.Combine(PcReleaseLocationKH3D, "Image", langFolder, file),
                extractkh1: ExtractKh1,
                extractkh2: ExtractKh2,
                extractbbs: ExtractBbs,
                extractrecom: ExtractRecom,
                extractkh3d: ExtractKh3d,
                ifRetry: retry,
                cancellationToken: token);
        }
    }
}
