using LibGit2Sharp;
using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class InstallAndUpdateTest : IDisposable
    {
        private readonly FakeUi _ui = new();
        private readonly MainViewModel _vm;
        private readonly IUserPrompt _previousPrompt = UserPrompt.Current;
        private readonly string _temp = Path.Combine(Path.GetTempPath(), $"openkh-av-install-{Guid.NewGuid():N}");

        public InstallAndUpdateTest()
        {
            Directory.CreateDirectory(_temp);
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            UserPrompt.Current = new UiUserPrompt(_ui);
            _vm = new MainViewModel(_ui);
            _vm.ReloadModsList();
        }

        public void Dispose()
        {
            UserPrompt.Current = _previousPrompt;
            TestInstall.Clear();
            foreach (var file in Directory.EnumerateFiles(_temp, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(_temp, true);
            GC.SuppressFinalize(this);
        }

        private string MakeZip(string name, string title)
        {
            var zip = Path.Combine(_temp, name + ".zip");
            File.Delete(zip);
            using var archive = ZipFile.Open(zip, ZipArchiveMode.Create);
            using var writer = new StreamWriter(archive.CreateEntry("mod.yml").Open());
            writer.Write($"title: {title}");
            return zip;
        }

        private Func<object, bool> InstallLocal(string file) => dialog =>
        {
            var install = (InstallModViewModel)dialog;
            install.UseLocalFile(file);
            return true;
        };

        [Fact]
        public async Task InstallZip_AddsAndSelects()
        {
            _ui.OnDialog = InstallLocal(MakeZip("zipmod", "Zip mod"));
            await _vm.AddModCommand.ExecuteAsync(null);
            Assert.Equal("zipmod", _vm.ModsList[0].Source);
            Assert.Same(_vm.ModsList[0], _vm.SelectedValue);
            Assert.Contains(_ui.Windows, w => w is ProgressViewModel p && p.Title == "Installing mod..." && p.IsClosed);
            Assert.False(_vm.IsBusy);
        }

        [Fact]
        public async Task InstallCancelled_DoesNothing()
        {
            _ui.OnDialog = _ => false;
            await _vm.AddModCommand.ExecuteAsync(null);
            Assert.Empty(_vm.ModsList);
        }

        [Fact]
        public async Task InstallError_ShowsGenericError()
        {
            _ui.OnDialog = InstallLocal(Path.Combine(_temp, "missing.zip"));
            await _vm.AddModCommand.ExecuteAsync(null);
            Assert.Equal("Generic error", _ui.Messages.Single().Title);
            Assert.False(_vm.IsBusy);
            Assert.Empty(_vm.ModsList);
        }

        [Fact]
        public async Task Overwrite_ReplacesEntry()
        {
            var zip = MakeZip("again", "Again");
            _ui.OnDialog = InstallLocal(zip);
            await _vm.AddModCommand.ExecuteAsync(null);
            _ui.Answer = true; // overwrite
            await _vm.AddModCommand.ExecuteAsync(null);
            Assert.Single(_vm.ModsList, m => m.Source == "again");
            Assert.Contains(_ui.Questions, q => q.Title == "Warning");
        }

        [Fact]
        public async Task InstallBlocked_AsksFirst()
        {
            var property = typeof(ConfigurationService).GetProperty(nameof(ConfigurationService.BlacklistedMods))!;
            var before = property.GetValue(null);
            property.SetValue(null, new List<string> { "bad/mod" });
            try
            {
                var install = new InstallModViewModel(_ui) { RepositoryName = "bad/mod" };
                _ui.Answer = false;
                Assert.False(await install.ConfirmInstall());
                Assert.Equal(("The selected mod violates OpenKH rules, therefore we do not recommend its installation. Do you wish to install it anyway?",
                    "Warning on installing bad/mod"), _ui.Questions.Single());
            }
            finally
            {
                property.SetValue(null, before);
            }
        }

        [Fact]
        public async Task InstallDialog_RepositoryNeedsAName()
        {
            var install = new InstallModViewModel(_ui);
            Assert.False(install.InstallCommand.CanExecute(null));
            install.RepositoryName = "OpenKH/mod-template";
            Assert.True(install.InstallCommand.CanExecute(null));
            Assert.True(await install.ConfirmInstall());
        }

        // A mod cloned from a local "origin" that then got one more commit.
        private string MakeModBehindOrigin(string source)
        {
            var origin = Path.Combine(_temp, "origin");
            Repository.Init(origin);
            var signature = new Signature("t", "t@t", DateTimeOffset.Now);
            using (var repo = new Repository(origin))
            {
                File.WriteAllText(Path.Combine(origin, "mod.yml"), "title: Git mod");
                Commands.Stage(repo, "*");
                repo.Commit("one", signature, signature);
            }
            var modPath = ModsService.GetModPath(source);
            Repository.Clone(origin, modPath);
            using (var repo = new Repository(origin))
            {
                File.WriteAllText(Path.Combine(origin, "mod.yml"), "title: Git mod v2");
                Commands.Stage(repo, "*");
                repo.Commit("two", signature, signature);
            }
            return modPath;
        }

        [Fact]
        public async Task FetchUpdates_SetsUpdateCount()
        {
            MakeModBehindOrigin("someone/gitmod");
            _vm.ReloadModsList();
            await _vm.FetchUpdates();
            Assert.Equal(1, _vm.ModsList.Single(m => m.Source == "someone/gitmod").UpdateCount);
        }

        [Fact]
        public async Task UpdateMod_BringsItToOrigin()
        {
            MakeModBehindOrigin("someone/gitmod");
            _vm.ReloadModsList();
            await _vm.FetchUpdates();
            var mod = _vm.ModsList.Single(m => m.Source == "someone/gitmod");
            await mod.UpdateCommand.ExecuteAsync(null);
            var updated = _vm.ModsList.Single(m => m.Source == "someone/gitmod");
            Assert.Equal("Git mod v2", updated.Title);
            Assert.Equal(0, updated.UpdateCount);
            Assert.Contains(_ui.Windows, w => w is ProgressViewModel p && p.Title == "Updating mod...");
        }
    }
}
