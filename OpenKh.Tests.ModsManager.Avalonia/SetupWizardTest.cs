using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class SetupWizardTest : IDisposable
    {
        private readonly FakeUi _ui = new();
        private readonly string _temp = Path.Combine(Path.GetTempPath(), $"openkh-av-wizard-{Guid.NewGuid():N}");
        private readonly string _steam;
        private readonly string _game;
        private readonly string _bundle;
        private readonly SetupWizardViewModel _vm;
        private readonly (string R, string R28, string V, bool P, int W, int E, string D) _before =
            (ConfigurationService.PcReleaseLocation, ConfigurationService.PcReleaseLocationKH3D, ConfigurationService.PCVersion,
             ConfigurationService.PanaceaInstalled, ConfigurationService.WizardVersionNumber, ConfigurationService.GameEdition,
             ConfigurationService.GameDataLocation);

        public SetupWizardTest()
        {
            _steam = Path.Combine(_temp, "Steam");
            _game = Path.Combine(_steam, "steamapps", "common", SteamLibrary.Kh1525Folder);
            _bundle = Path.Combine(_temp, "app");
            Directory.CreateDirectory(_game);
            Directory.CreateDirectory(_bundle);
            File.WriteAllText(Path.Combine(_steam, "steamapps", "libraryfolders.vdf"), "\"libraryfolders\"\n{\n\"0\"\n{\n\"path\"\t\t\"" + _steam + "\"\n}\n}\n");
            File.WriteAllText(Path.Combine(_bundle, PanaceaInstaller.DllName), "panacea");
            foreach (var dependency in PanaceaInstaller.Dependencies)
                File.WriteAllText(Path.Combine(_bundle, dependency), "d");
            ConfigurationService.PcReleaseLocation = null;
            ConfigurationService.PcReleaseLocationKH3D = null;
            ConfigurationService.PCVersion = "Steam";
            ConfigurationService.GameDataLocation = Path.Combine(_temp, "data");
            _vm = new SetupWizardViewModel(_ui) { SteamRoots = () => new[] { _steam }, PanaceaSourceDir = _bundle };
        }

        public void Dispose()
        {
            ConfigurationService.PcReleaseLocation = _before.R;
            ConfigurationService.PcReleaseLocationKH3D = _before.R28;
            ConfigurationService.PCVersion = _before.V;
            ConfigurationService.PanaceaInstalled = _before.P;
            ConfigurationService.WizardVersionNumber = _before.W;
            ConfigurationService.GameEdition = _before.E;
            ConfigurationService.GameDataLocation = _before.D;
            Directory.Delete(_temp, true);
            GC.SuppressFinalize(this);
        }

        private void MakeGameValid() => File.WriteAllText(Path.Combine(_game, "steam_api64.dll"), "");

        [Fact]
        public void Next_DisabledUntilGameFolderValid()
        {
            _vm.PcReleaseLocation = _game;
            Assert.False(_vm.NextCommand.CanExecute(null));
            MakeGameValid();
            _vm.PcReleaseLocation = _game;
            Assert.True(_vm.NextCommand.CanExecute(null));
        }

        [Fact]
        public void PageOrder_Steam()
        {
            MakeGameValid();
            _vm.PcReleaseLocation = _game;
            var pages = new List<WizardPage> { _vm.Page };
            _vm.NextCommand.Execute(null); pages.Add(_vm.Page);
            _vm.NextCommand.Execute(null); pages.Add(_vm.Page);
            _vm.NextCommand.Execute(null); pages.Add(_vm.Page);
            Assert.False(_vm.NextCommand.CanExecute(null));
            _vm.OverrideGameDataFound = true;
            _vm.NextCommand.Execute(null); pages.Add(_vm.Page);
            Assert.Equal(new[] { WizardPage.GameEdition, WizardPage.Panacea, WizardPage.LuaBackend, WizardPage.GameData, WizardPage.Last }, pages);
            _vm.BackCommand.Execute(null);
            Assert.Equal(WizardPage.GameData, _vm.Page);
        }

        [Fact]
        public async Task Detect_FillsFolders()
        {
            MakeGameValid();
            await _vm.DetectInstallsCommand.ExecuteAsync(null);
            Assert.Equal(_game, _vm.PcReleaseLocation);
            Assert.Equal(_game, ConfigurationService.PcReleaseLocation);
            Assert.Equal("Success", _ui.Messages.Single().Title);
            Assert.StartsWith("Kingdom Hearts HD 1.5+2.5: FOUND\nKingdom Hearts HD 2.8: MISSING", _ui.Messages.Single().Text);
        }

        [Fact]
        public async Task Detect_OtherLauncher_IsUnsupported()
        {
            _vm.LauncherIndex = 1;
            Assert.Equal("Other", ConfigurationService.PCVersion);
            await _vm.DetectInstallsCommand.ExecuteAsync(null);
            Assert.Equal("Unsupported", _ui.Messages.Single().Title);
        }

        [Fact]
        public void PanaceaPage_ShowsInstalled_ForWpfInstall()
        {
            MakeGameValid();
            _vm.PcReleaseLocation = _game;
            Assert.False(_vm.IsPanaceaInstalled);
            File.WriteAllText(Path.Combine(_game, "version.dll"), "panacea");
            _vm.RefreshInstallState();
            Assert.True(_vm.IsPanaceaInstalled);
            Assert.True(ConfigurationService.PanaceaInstalled);
        }

        [SkippableFact]
        public async Task PanaceaInstall_CopiesVersionDll_AndReportsProtonOption()
        {
            Skip.If(OperatingSystem.IsWindows());
            MakeGameValid();
            _vm.PcReleaseLocation = _game;
            await _vm.InstallPanaceaCommand.ExecuteAsync(null);
            Assert.True(File.Exists(Path.Combine(_game, "version.dll")));
            Assert.True(_vm.IsPanaceaInstalled);
            Assert.True(_vm.IsProtonOptionMissing);
            Assert.Equal("WINEDLLOVERRIDES=\"version=n,b\" %command%", _vm.NeededLaunchOption);
            await _vm.RemovePanaceaCommand.ExecuteAsync(null);
            Assert.False(File.Exists(Path.Combine(_game, "version.dll")));
            Assert.False(_vm.IsPanaceaInstalled);
        }

        [SkippableFact]
        public async Task LuaConfigure_WritesTomlForTickedGames()
        {
            Skip.If(OperatingSystem.IsWindows());
            MakeGameValid();
            _vm.PcReleaseLocation = _game;
            File.WriteAllText(Path.Combine(_game, "LuaBackend.dll"), "");
            File.WriteAllText(Path.Combine(_game, "LuaBackend.toml"),
                "[recom]\nscripts = [{ path = \"scripts/recom/\", relative = true }]\n");
            _vm.RefreshInstallState();
            Assert.True(_vm.IsLuaBackendInstalled);
            _vm.LuaRecom = true;
            await _vm.ConfigureLuaBackendCommand.ExecuteAsync(null);
            Assert.Contains("mod/Recom/scripts", File.ReadAllText(Path.Combine(_game, "LuaBackend.toml")));
        }

        [Fact]
        public async Task Extraction_ReportsProgress_AndCancels()
        {
            var started = new TaskCompletionSource();
            _vm.Extractor = async (location, progress, retry, token) =>
            {
                progress(0.5f);
                started.SetResult();
                await Task.Delay(Timeout.Infinite, token);
            };
            var run = _vm.ExtractGameDataCommand.ExecuteAsync(null);
            await started.Task;
            Assert.True(_vm.IsExtracting);
            Assert.Equal(0.5, _vm.ExtractionProgress, 3);
            Assert.False(_vm.BackCommand.CanExecute(null));
            _vm.Cancel();
            await run;
            Assert.False(_vm.IsExtracting);
        }

        [Fact]
        public async Task Extraction_Success_MarksComplete()
        {
            _vm.Extractor = (location, progress, retry, token) =>
            {
                Directory.CreateDirectory(Path.Combine(location, "Recom", "SYS"));
                return Task.CompletedTask;
            };
            await _vm.ExtractGameDataCommand.ExecuteAsync(null);
            Assert.True(_vm.IsExtractionComplete);
            Assert.True(_vm.IsGameDataFound);
        }

        [Fact]
        public void Finish_SetsWizardVersionAndPcEdition()
        {
            ConfigurationService.WizardVersionNumber = 0;
            _vm.FinishCommand.Execute(null);
            Assert.Equal(1, ConfigurationService.WizardVersionNumber);
            Assert.Equal(2, ConfigurationService.GameEdition);
            Assert.True(_vm.IsClosed);
        }
    }
}
