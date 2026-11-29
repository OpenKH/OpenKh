using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using OpenKh.Tools.ModsManager.Avalonia;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class MainWindowTest
    {
        internal static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestApp));

        [Fact]
        public void MainWindow_Opens_WithMenus()
        {
            var headers = Session.Dispatch(() =>
            {
                var window = new MainWindow { DataContext = new MainViewModel(new FakeUi()) };
                window.Show();
                var menu = window.GetLogicalDescendants().OfType<Menu>().First();
                var result = menu.Items.OfType<MenuItem>().Select(i => i.Header?.ToString()).ToList();
                window.Close();
                return result;
            }, CancellationToken.None).Result;
            Assert.Equal(new[] { "_Mods", "Mod Loader", "_Settings", "_Info", "Presets" }, headers.Take(5));
        }
    
        [Fact]
        public void MainWindow_ShowsModsAndDetails()
        {
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            TestInstall.AddMod("shown", "Shown mod");
            try
            {
                var (items, title) = Session.Dispatch(() =>
                {
                    var vm = new MainViewModel(new FakeUi());
                    vm.ReloadModsList();
                    var window = new MainWindow { DataContext = vm };
                    window.Show();
                    var list = window.GetLogicalDescendants().OfType<ListBox>().First(l => l.Name == "ModList");
                    vm.SelectedValue = vm.ModsList[0];
                    Dispatcher.UIThread.RunJobs();
                    var details = window.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "DetailsTitle");
                    var result = (list.ItemCount, details?.Text);
                    window.Close();
                    return result;
                }, CancellationToken.None).Result;
                Assert.Equal(1, items);
                Assert.Equal("Shown mod", title);
            }
            finally
            {
                TestInstall.Clear();
            }
        }
    }
}
