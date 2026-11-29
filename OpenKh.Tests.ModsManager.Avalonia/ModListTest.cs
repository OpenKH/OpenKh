using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class ModListTest : IDisposable
    {
        private readonly FakeUi _ui = new();
        private readonly MainViewModel _vm;

        public ModListTest()
        {
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            TestInstall.AddMod("a");
            TestInstall.AddMod("b");
            TestInstall.AddMod("c", "C title", ("dll/x.dll", "x"), ("scripts/y.lua", "y"));
            _vm = new MainViewModel(_ui);
            _vm.ReloadModsList();
        }

        public void Dispose()
        {
            // The update check a game change starts still reads the mods (Windows cannot delete open files).
            _vm.UpdatesChecked.Wait(TimeSpan.FromSeconds(30));
            TestInstall.Clear();
            GC.SuppressFinalize(this);
        }

        private ModViewModel Mod(string source) => _vm.ModsList.Single(m => m.Source == source);

        [Fact]
        public void List_ShowsInstalledMods()
        {
            Assert.Equal(new[] { "a", "b", "c" }, _vm.ModsList.Select(m => m.Source).OrderBy(s => s));
            Assert.Equal("C title", Mod("c").Title);
            Assert.Equal("Tester", Mod("c").Author);
            Assert.Equal("about c", Mod("c").Description);
            Assert.True(Mod("c").IsLocal);
        }

        [Fact]
        public void Enable_WritesListInOrder()
        {
            var order = _vm.ModsList.Select(m => m.Source).ToList();
            Mod(order[2]).Enabled = true;
            Mod(order[0]).Enabled = true;
            Assert.Equal(new[] { order[0], order[2] }, ConfigurationService.EnabledMods);
        }

        [Fact]
        public void MoveUp_ChangesOrderAndList()
        {
            foreach (var mod in _vm.ModsList)
                mod.Enabled = true;
            var order = _vm.ModsList.Select(m => m.Source).ToList();
            _vm.SelectedValue = Mod(order[2]);
            _vm.MoveUpCommand.Execute(null);
            Assert.Equal(new[] { order[0], order[2], order[1] }, _vm.ModsList.Select(m => m.Source));
            Assert.Equal(new[] { order[0], order[2], order[1] }, ConfigurationService.EnabledMods);
            Assert.Same(Mod(order[2]), _vm.SelectedValue);
        }

        [Fact]
        public void MoveTop_And_MoveDown()
        {
            var order = _vm.ModsList.Select(m => m.Source).ToList();
            _vm.SelectedValue = Mod(order[0]);
            Assert.False(_vm.MoveTopCommand.CanExecute(null));
            Assert.False(_vm.MoveUpCommand.CanExecute(null));
            Assert.True(_vm.MoveDownCommand.CanExecute(null));
            _vm.SelectedValue = Mod(order[2]);
            Assert.False(_vm.MoveDownCommand.CanExecute(null));
            _vm.MoveTopCommand.Execute(null);
            Assert.Equal(order[2], _vm.ModsList[0].Source);
        }

        [Fact]
        public async Task Remove_AsksThenDeletes()
        {
            _vm.SelectedValue = Mod("b");
            _ui.Answer = false;
            await _vm.RemoveModCommand.ExecuteAsync(null);
            Assert.Equal(("Do you want to delete the mod 'b'?", "Remove mod b"), _ui.Questions.Single());
            Assert.True(Directory.Exists(ModsService.GetModPath("b")));

            _ui.Answer = true;
            await _vm.RemoveModCommand.ExecuteAsync(null);
            Assert.False(Directory.Exists(ModsService.GetModPath("b")));
            Assert.DoesNotContain(_vm.ModsList, m => m.Source == "b");
        }

        [Fact]
        public void Remove_NeedsASelection()
        {
            Assert.False(_vm.RemoveModCommand.CanExecute(null));
            _vm.SelectedValue = Mod("a");
            Assert.True(_vm.RemoveModCommand.CanExecute(null));
        }

        [Fact]
        public void OpenModFolder_OpensItsPath()
        {
            _vm.SelectedValue = Mod("a");
            _vm.OpenModFolderCommand.Execute(null);
            Assert.Equal(ModsService.GetModPath("a"), _ui.Opened.Single());
        }

        [Fact]
        public void FilesToPatch_ListsAssets() => Assert.Equal("dll/x.dll\nscripts/y.lua", Mod("c").FilesToPatch);

        [Fact]
        public void ToggleSelected_FlipsEnabled()
        {
            _vm.SelectedValue = Mod("a");
            _vm.ToggleSelectedCommand.Execute(null);
            Assert.True(Mod("a").Enabled);
            Assert.Contains("a", ConfigurationService.EnabledMods);
        }

        [Fact]
        public void GameChange_ReloadsList()
        {
            _vm.GameIndex = 1;
            Assert.Empty(_vm.ModsList);
            _vm.GameIndex = 3;
            Assert.Equal(3, _vm.ModsList.Count);
        }
    }
}
