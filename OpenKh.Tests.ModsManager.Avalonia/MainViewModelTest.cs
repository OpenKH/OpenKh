using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class MainViewModelTest
    {
        private readonly FakeUi _ui = new();

        [Fact]
        public void ImportedInstall_OpensOnLastGame()
        {
            ConfigurationService.LaunchGame = "Recom";
            ConfigurationService.WizardVersionNumber = 1;
            var vm = new MainViewModel(_ui);
            vm.StartUp();
            Assert.Equal(3, vm.GameIndex);
            Assert.DoesNotContain(_ui.Windows, w => w is SetupWizardViewModel);
        }

        [Fact]
        public void FreshInstall_OpensWizard()
        {
            ConfigurationService.WizardVersionNumber = 0;
            var vm = new MainViewModel(_ui);
            vm.StartUp();
            Assert.Contains(_ui.Windows, w => w is SetupWizardViewModel);
            ConfigurationService.WizardVersionNumber = 1;
        }

        [Fact]
        public async Task Wizard_InstallingPanacea_ShowsItsMenu()
        {
            var before = ConfigurationService.PanaceaInstalled;
            ConfigurationService.PanaceaInstalled = false;
            var vm = new MainViewModel(_ui);
            var changed = new List<string>();
            vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            _ui.OnDialog = _ => { ConfigurationService.PanaceaInstalled = true; return true; };
            await vm.WizardCommand.ExecuteAsync(null);
            Assert.Contains(nameof(MainViewModel.IsPanaceaInstalled), changed);
            Assert.True(vm.IsPanaceaInstalled);
            ConfigurationService.PanaceaInstalled = before;
        }

        [Fact]
        public void GameIndex_SetsLaunchGame()
        {
            var vm = new MainViewModel(_ui);
            vm.GameIndex = 1;
            Assert.Equal("kh1", ConfigurationService.LaunchGame);
            vm.GameIndex = 3;
            Assert.Equal("Recom", ConfigurationService.LaunchGame);
        }

        [Fact]
        public void DarkMode_Toggles_Config()
        {
            var vm = new MainViewModel(_ui);
            var before = ConfigurationService.DarkMode;
            vm.DarkMode = !before;
            Assert.Equal(!before, ConfigurationService.DarkMode);
            vm.DarkMode = before;
        }

        [Fact]
        public void InfoLinks_OpenTheWindowsAppUrls()
        {
            var vm = new MainViewModel(_ui);
            vm.OpenLinkCommand.Execute("https://openkh.dev");
            Assert.Equal("https://openkh.dev", _ui.Opened.Single());
        }
    }
}
