using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    /// <summary>
    /// Saves renders of the windows for a person to look at: set OPENKH_SCREENSHOTS to a folder. Skipped otherwise.
    /// </summary>
    [Collection("Install")]
    public class Screenshots
    {
        private static readonly string Folder = Environment.GetEnvironmentVariable("OPENKH_SCREENSHOTS");

        public static void Save(Window window, string name)
        {
            Dispatcher.UIThread.RunJobs();
            window.CaptureRenderedFrame()?.Save(Path.Combine(Folder, name + ".png"));
        }

        [Fact]
        public void MainWindow()
        {
            if (string.IsNullOrEmpty(Folder))
                return;
            Directory.CreateDirectory(Folder);
            ConfigurationService.LaunchGame = "Recom";
            TestInstall.Clear();
            TestInstall.AddMod("KH1-in-ReCom", "KH1 Combat in Re:Chain of Memories", ("dll/kh1-recom.dll", "x"));
            TestInstall.AddMod("ReCoM - 60 FPS Script", "ReCoM - 60 FPS Script", ("scripts/recom_cutscene60.lua", "y"));
            try
            {
                MainWindowTest.Session.Dispatch(() =>
                {
                    foreach (var dark in new[] { true, false })
                    {
                        var vm = new MainViewModel(new FakeUi());
                        vm.ReloadModsList();
                        vm.ModsList[0].Enabled = true;
                        OpenKh.Tools.ModsManager.Avalonia.App.ApplyTheme(dark);
                        var window = new MainWindow { DataContext = vm, Width = 900, Height = 520 };
                        window.Show();
                        Save(window, dark ? "main-dark-empty" : "main-light-empty");
                        vm.SelectedValue = vm.ModsList[0];
                        Save(window, dark ? "main-dark-selected" : "main-light-selected");
                        vm.IsLogVisible = true;
                        vm.LogLines.Add("[0.000] INF Building ReCoM - 60 FPS Script for PC - Default");
                        vm.LogLines.Add("[0.009] INF Building KH1-in-ReCom for PC - Default");
                        Save(window, dark ? "main-dark-log" : "main-light-log");
                        window.Close();
                    }
                }, CancellationToken.None).Wait();
            }
            finally
            {
                TestInstall.Clear();
            }
        }
    
        [Fact]
        public void Dialogs()
        {
            if (string.IsNullOrEmpty(Folder))
                return;
            Directory.CreateDirectory(Folder);
            MainWindowTest.Session.Dispatch(() =>
            {
                OpenKh.Tools.ModsManager.Avalonia.App.ApplyTheme(true);
                var install = new InstallModWindow { DataContext = new InstallModViewModel(new FakeUi()) };
                install.Show();
                Save(install, "install-dialog");
                install.Close();
                var progress = new ProgressWindow
                {
                    DataContext = new ProgressViewModel("Installing", "OpenKH/mod-template") { ProgressText = "Extracting 'mod.yml'...", ProgressValue = 0.4 },
                };
                progress.Show();
                Save(progress, "progress");
                progress.Close();
                Presets.Save("Everything", new[] { "a" });
                var presets = new PresetsWindow { DataContext = new PresetsViewModel(new FakeUi(), new MainViewModel(new FakeUi())) };
                presets.Show();
                Save(presets, "presets");
                presets.Close();
                Presets.Remove("Everything");
                var wizardVm = new SetupWizardViewModel(new FakeUi()) { SteamRoots = () => Array.Empty<string>() };
                var wizard = new SetupWizardWindow { DataContext = wizardVm };
                wizard.Show();
                Save(wizard, "wizard-1-edition");
                foreach (var page in new[] { "2-panacea", "3-lua", "4-data", "5-last" })
                {
                    typeof(SetupWizardViewModel).GetProperty("Page")!.SetValue(wizardVm, Enum.Parse<WizardPage>(
                        page switch { "2-panacea" => "Panacea", "3-lua" => "LuaBackend", "4-data" => "GameData", _ => "Last" }));
                    Save(wizard, "wizard-" + page);
                }
                wizard.Close();
            }, CancellationToken.None).Wait();
        }
    }
}
