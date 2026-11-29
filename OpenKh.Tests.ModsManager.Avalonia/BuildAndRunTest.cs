using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class BuildAndRunTest : IDisposable
    {
        private readonly FakeUi _ui = new();
        private readonly MainViewModel _vm;
        private readonly string _temp = Path.Combine(Path.GetTempPath(), $"openkh-av-run-{Guid.NewGuid():N}");
        private readonly string _game;
        private readonly string _steam;
        private readonly (string Release, string Version, bool Panacea) _before =
            (ConfigurationService.PcReleaseLocation, ConfigurationService.PCVersion, ConfigurationService.PanaceaInstalled);

        public BuildAndRunTest()
        {
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            _game = Path.Combine(_temp, "game");
            _steam = Path.Combine(_temp, "Steam");
            Directory.CreateDirectory(_game);
            ConfigurationService.PcReleaseLocation = _game;
            ConfigurationService.PCVersion = "Steam";
            ConfigurationService.PanaceaInstalled = true;
            _vm = new MainViewModel(_ui) { SteamRoots = () => new[] { _steam } };
        }

        public void Dispose()
        {
            ConfigurationService.PcReleaseLocation = _before.Release;
            ConfigurationService.PCVersion = _before.Version;
            ConfigurationService.PanaceaInstalled = _before.Panacea;
            TestInstall.Clear();
            Directory.Delete(_temp, true);
            if (Directory.Exists(ConfigurationService.CompiledModPath))
                Directory.Delete(ConfigurationService.CompiledModPath, true);
            GC.SuppressFinalize(this);
        }

        private void LaunchOptions(string value)
        {
            var dir = Path.Combine(_steam, "userdata", "1", "config");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "localconfig.vdf"),
                "\"UserLocalConfigStore\"\n{\n\"Software\"\n{\n\"Valve\"\n{\n\"Steam\"\n{\n\"apps\"\n{\n\"2552430\"\n{\n" +
                (value == null ? "" : "\"LaunchOptions\"\t\t\"" + value.Replace("\"", "\\\"") + "\"\n") + "}\n}\n}\n}\n}\n}\n");
        }

        private void EnableFixtureMod()
        {
            TestInstall.AddMod("fixture", "Fixture", ("dll/x.dll", "dll"));
            ConfigurationService.EnabledMods = new[] { "fixture" };
            _vm.ReloadModsList();
        }

        [Fact]
        public async Task Build_RunsPatcherAndShowsLog()
        {
            EnableFixtureMod();
            await _vm.BuildCommand.ExecuteAsync(null);
            Assert.Equal("dll", File.ReadAllText(Path.Combine(ConfigurationService.CompiledModPath, "dll", "x.dll")));
            Assert.True(_vm.IsLogVisible);
            for (var i = 0; i < 40 && !_vm.LogLines.Any(l => l.Contains("Building fixture")); i++)
                await Task.Delay(50);
            Assert.Contains(_vm.LogLines, l => l.Contains("Building fixture"));
            Assert.False(_vm.IsBusy);
        }

        [Fact]
        public async Task BuildFast_AlsoBuilds()
        {
            EnableFixtureMod();
            await _vm.BuildFastCommand.ExecuteAsync(null);
            Assert.True(File.Exists(Path.Combine(ConfigurationService.CompiledModPath, "dll", "x.dll")));
        }

        [SkippableFact]
        public async Task Run_WarnsWithoutProtonOverride()
        {
            Skip.If(OperatingSystem.IsWindows());
            LaunchOptions("%command%");
            _ui.Answer = false;
            await _vm.RunCommand.ExecuteAsync(null);
            Assert.Contains("WINEDLLOVERRIDES=\"version=n,b\" %command%", _ui.Questions.Single().Text);
            Assert.Empty(_ui.Opened);

            _ui.Answer = true;
            await _vm.RunCommand.ExecuteAsync(null);
            Assert.Equal("steam://rungameid/2552430", _ui.Opened.Single());
            Assert.Contains("quick_launch=Recom", File.ReadAllLines(Path.Combine(_game, "panacea_settings.txt")));
        }

        [SkippableFact]
        public async Task Run_WithOverride_LaunchesWithoutQuestion()
        {
            Skip.If(OperatingSystem.IsWindows());
            LaunchOptions("WINEDLLOVERRIDES=\"version=n,b\" %command%");
            await _vm.RunCommand.ExecuteAsync(null);
            Assert.Empty(_ui.Questions);
            Assert.Equal("steam://rungameid/2552430", _ui.Opened.Single());
        }

        [Fact]
        public async Task Run_MissingGameFolder_ShowsRunError()
        {
            ConfigurationService.PcReleaseLocation = Path.Combine(_temp, "missing");
            await _vm.RunCommand.ExecuteAsync(null);
            Assert.Equal(("Unable to locate KINGDOM HEARTS HD 1.5+2.5 ReMIX install. Please re-run the setup wizard and confirm it is correct.", "Run error"),
                _ui.Messages.Single());
        }

        [Fact]
        public async Task Run_NotSteam_ExplainsSteamIsNeeded()
        {
            ConfigurationService.PCVersion = "Other";
            await _vm.RunCommand.ExecuteAsync(null);
            Assert.Equal("Run error", _ui.Messages.Single().Title);
            Assert.Empty(_ui.Opened);
        }

        [SkippableFact]
        public async Task BuildAndRun_BuildsThenLaunches()
        {
            Skip.If(OperatingSystem.IsWindows());
            EnableFixtureMod();
            LaunchOptions("WINEDLLOVERRIDES=\"version=n,b\" %command%");
            await _vm.BuildAndRunCommand.ExecuteAsync(null);
            Assert.True(File.Exists(Path.Combine(ConfigurationService.CompiledModPath, "dll", "x.dll")));
            Assert.Equal("steam://rungameid/2552430", _ui.Opened.Single());
        }

        [Fact]
        public void BuildLog_KeepsTheLast2000LinesInOrder()
        {
            for (var i = 0; i < 3000; i++)
                _vm.AppendLogLine($"line {i}");
            _vm.FlushLog();
            Assert.Equal(2000, _vm.LogLines.Count);
            Assert.Equal("line 1000", _vm.LogLines[0]);
            Assert.Equal("line 2999", _vm.LogLines[^1]);
        }

        [Fact]
        public void PanaceaToggle_WritesSettings()
        {
            _vm.PanaceaConsoleEnabled = true;
            Assert.Contains("show_console=True", File.ReadAllLines(Path.Combine(_game, "panacea_settings.txt")));
            _vm.PanaceaDebugLogEnabled = true;
            _vm.PanaceaConsoleEnabled = false;
            Assert.False(_vm.PanaceaDebugLogEnabled);
            Assert.Contains("debug_log=False", File.ReadAllLines(Path.Combine(_game, "panacea_settings.txt")));
        }

        [Fact]
        public async Task FastRestore_DeletesCompiled()
        {
            EnableFixtureMod();
            await _vm.BuildCommand.ExecuteAsync(null);
            _vm.FastRestoreCommand.Execute(null);
            Assert.False(Directory.Exists(ConfigurationService.CompiledModPath));
        }
    }
}
