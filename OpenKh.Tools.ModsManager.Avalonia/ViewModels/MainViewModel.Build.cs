using CommunityToolkit.Mvvm.Input;
using OpenKh.Common;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>Build, run (through Steam), the Build log and Panacea's settings.</summary>
    public partial class MainViewModel
    {
        private const int MaxLogLines = 2000;
        private bool _isLogVisible;

        public AsyncRelayCommand BuildCommand { get; private set; }
        public AsyncRelayCommand BuildFastCommand { get; private set; }
        public AsyncRelayCommand RunCommand { get; private set; }
        public AsyncRelayCommand BuildAndRunCommand { get; private set; }
        public RelayCommand FastRestoreCommand { get; private set; }
        public RelayCommand CloseLogCommand { get; private set; }

        /// <summary>Where Steam is installed; tests point it at a fake folder.</summary>
        public Func<IEnumerable<string>> SteamRoots { get; set; } = SteamLibrary.SteamRoots;

        public ObservableCollection<string> LogLines { get; } = new();

        public bool IsLogVisible
        {
            get => _isLogVisible;
            set => SetProperty(ref _isLogVisible, value);
        }

        partial void OnBusyChanged()
        {
            BuildCommand?.NotifyCanExecuteChanged();
            BuildFastCommand?.NotifyCanExecuteChanged();
            RunCommand?.NotifyCanExecuteChanged();
            BuildAndRunCommand?.NotifyCanExecuteChanged();
        }

        private void InitializeBuild()
        {
            BuildCommand = new AsyncRelayCommand(() => Build(false), () => !IsBusy);
            BuildFastCommand = new AsyncRelayCommand(() => Build(true), () => !IsBusy);
            RunCommand = new AsyncRelayCommand(Run, () => !IsBusy);
            BuildAndRunCommand = new AsyncRelayCommand(async () =>
            {
                if (await Build(false))
                    await Run();
            }, () => !IsBusy);
            FastRestoreCommand = new RelayCommand(() =>
            {
                if (Directory.Exists(ConfigurationService.CompiledModPath))
                    Directory.Delete(ConfigurationService.CompiledModPath, true);
            });
            CloseLogCommand = new RelayCommand(() => IsLogVisible = false);
            Log.OnLogDispatch += (ms, tag, message) => AppendLogLine($"[{ms / 1000.0:F3}] {tag} {message}");
            InitializePanaceaSettings();
        }

        private readonly ConcurrentQueue<string> _pendingLog = new();
        private int _flushScheduled;

        /// <summary>
        /// Queues a Build log line (from the log's thread); the lines that arrive before the UI thread gets to them
        /// are added in one go, so a long Build does not post one UI job per line.
        /// </summary>
        public void AppendLogLine(string line)
        {
            _pendingLog.Enqueue(line);
            if (Interlocked.Exchange(ref _flushScheduled, 1) == 0)
                _ = Ui.OnUi(FlushLog);
        }

        /// <summary>Moves the queued lines into the log, keeping the last 2000.</summary>
        public void FlushLog()
        {
            Interlocked.Exchange(ref _flushScheduled, 0);
            var lines = new List<string>();
            while (_pendingLog.TryDequeue(out var line))
                lines.Add(line);
            if (lines.Count == 0)
                return;
            if (lines.Count >= MaxLogLines)
            {
                LogLines.Clear();
                lines = lines.GetRange(lines.Count - MaxLogLines, MaxLogLines);
            }
            else
            {
                var overflow = LogLines.Count + lines.Count - MaxLogLines;
                for (var i = 0; i < overflow; i++)
                    LogLines.RemoveAt(0);
            }
            foreach (var line in lines)
                LogLines.Add(line);
        }

        private async Task<bool> Build(bool fast)
        {
            LogLines.Clear();
            IsLogVisible = true;
            IsBusy = true;
            try
            {
                return await ModsService.RunPatcherAsync(fast);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool IsKh3d => ConfigurationService.LaunchGame == "kh3d";

        private string GameFolder => IsKh3d ? ConfigurationService.PcReleaseLocationKH3D : ConfigurationService.PcReleaseLocation;

        private async Task Run()
        {
            var gameFolder = GameFolder;
            if (string.IsNullOrEmpty(gameFolder) || !Directory.Exists(gameFolder))
            {
                await Ui.ShowMessage(IsKh3d
                    ? "Unable to locate KINGDOM HEARTS HD 2.8 Final Chapter Prologue install. Please re-run the setup wizard and confirm it is correct."
                    : "Unable to locate KINGDOM HEARTS HD 1.5+2.5 ReMIX install. Please re-run the setup wizard and confirm it is correct.",
                    "Run error");
                return;
            }
            var steamAppIdTrick = IsKh3d ? ConfigurationService.SteamAPITrick28 : ConfigurationService.SteamAPITrick1525;
            if (ConfigurationService.PCVersion != "Steam" || steamAppIdTrick)
            {
                await Ui.ShowMessage(
                    "This Mods Manager starts the games through Steam. Select \"Steam\" as the launcher in the setup wizard" +
                    " and delete steam_appid.txt there if you created it.",
                    "Run error");
                return;
            }

            if (ConfigurationService.PanaceaInstalled)
            {
                if (!OperatingSystem.IsWindows() && !await ConfirmProtonOption())
                    return;
                PanaceaSettings.PrepareLaunch(gameFolder, PanaceaSettings.ModPathFor(ConfigurationService.CompiledModPath),
                    ConfigurationService.LaunchGame);
            }
            Ui.Open("steam://rungameid/" + (IsKh3d ? SteamLibrary.Kh28AppId : SteamLibrary.Kh1525AppId));
        }

        // Under Proton the game loads Panacea's version.dll only with a WINEDLLOVERRIDES launch option.
        private async Task<bool> ConfirmProtonOption()
        {
            var roots = SteamRoots().ToList();
            if (roots.Count == 0)
                return true;
            var proxy = PanaceaInstaller.ProxyName(windows: false);
            var options = SteamLibrary.LaunchOptions(roots, IsKh3d ? SteamLibrary.Kh28AppId : SteamLibrary.Kh1525AppId);
            if (SteamLibrary.LoadsProxy(options, proxy))
                return true;
            return await Ui.AskYesNo(
                $"Panacea is installed as {proxy}, which the game loads under Proton only with this launch option in Steam " +
                $"(the game's Properties, General, Launch Options):\n\n{SteamLibrary.NeededLaunchOption(proxy)}\n\n" +
                "Without it the game starts without mods. Launch anyway?",
                "Proton launch option");
        }
    }
}
