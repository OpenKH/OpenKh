using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class CollectionsAndPresetsTest : IDisposable
    {
        private readonly FakeUi _ui = new();
        private readonly MainViewModel _vm;

        public CollectionsAndPresetsTest()
        {
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            ClearCollections();
            _vm = new MainViewModel(_ui);
        }

        public void Dispose()
        {
            TestInstall.Clear();
            ClearCollections();
            foreach (var preset in Presets.List().ToList())
                Presets.Remove(preset);
            GC.SuppressFinalize(this);
        }

        private static void ClearCollections()
        {
            TestInstall.DeleteTree(ConfigurationService.InstalledCollectionsPath);
            Directory.CreateDirectory(ConfigurationService.InstalledCollectionsPath);
            ConfigurationService.EnabledCollectionMods = new Dictionary<string, Dictionary<string, bool>>();
        }

        private static void AddCollection()
        {
            var dir = Path.Combine(ConfigurationService.InstalledCollectionsPath, "someone", "pack");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "mod.yml"),
                "title: Pack\noriginalAuthor: Someone\nisCollection: true\nassets:\n" +
                "- name: base.bin\n  method: copy\n  game: Recom\n  source:\n  - name: base.bin\n" +
                "- name: extra.bin\n  method: copy\n  game: Recom\n  collectionOptional: true\n  source:\n  - name: extra.bin\n" +
                "- name: more.bin\n  method: copy\n  game: Recom\n  collectionOptional: true\n  source:\n  - name: more.bin\n");
        }

        [Fact]
        public async Task CollectionToggle_WritesJsonAndFilesToPatch()
        {
            AddCollection();
            _vm.ReloadModsList();
            var pack = _vm.ModsList.Single(m => m.Source == "someone/pack");
            Assert.True(pack.IsCollection);
            Assert.Equal("base.bin", pack.FilesToPatch);

            _ui.OnDialog = dialog =>
            {
                var settings = (CollectionSettingsViewModel)dialog;
                Assert.Equal(new[] { "extra.bin", "more.bin" }, settings.Options.Select(o => o.Name));
                settings.Options[0].Enabled = true;
                return true;
            };
            await pack.CollectionSettingsCommand.ExecuteAsync(null);

            Assert.True(ConfigurationService.EnabledCollectionMods["someone/pack"]["extra.bin"]);
            Assert.False(ConfigurationService.EnabledCollectionMods["someone/pack"]["more.bin"]);
            Assert.Equal("base.bin\nextra.bin (optional, enabled)", pack.FilesToPatch);
        }

        [Fact]
        public async Task PresetSaveApplyRemove()
        {
            TestInstall.AddMod("a");
            TestInstall.AddMod("b");
            _vm.ReloadModsList();
            _vm.ModsList.Single(m => m.Source == "b").Enabled = true;

            var presets = new PresetsViewModel(_ui, _vm);
            presets.NewName = "only b";
            presets.SaveCommand.Execute(null);
            Assert.Contains("only b", presets.PresetList);

            _vm.ModsList.Single(m => m.Source == "a").Enabled = true;
            presets.SelectedPreset = "only b";
            await presets.ApplyCommand.ExecuteAsync(null);
            Assert.Equal(new[] { "b" }, ConfigurationService.EnabledMods);
            Assert.True(presets.IsClosed);

            presets = new PresetsViewModel(_ui, _vm) { SelectedPreset = "only b" };
            _ui.Answer = true;
            await presets.RemoveCommand.ExecuteAsync(null);
            Assert.Equal(("Do you want to remove only b preset.", "Delete Confirmation"), _ui.Questions.Single());
            Assert.DoesNotContain("only b", presets.PresetList);
        }

        [Fact]
        public async Task PresetMissing_ShowsCannotFind()
        {
            var presets = new PresetsViewModel(_ui, _vm) { SelectedPreset = "gone" };
            await presets.ApplyCommand.ExecuteAsync(null);
            Assert.Equal(("Cannot find preset", "Error"), _ui.Messages.Single());
        }

        [Fact]
        public async Task PresetsMenu_OpensDialog()
        {
            await _vm.OpenPresetMenuCommand.ExecuteAsync(null);
            Assert.IsType<PresetsViewModel>(_ui.Windows.Single());
        }
    }
}
