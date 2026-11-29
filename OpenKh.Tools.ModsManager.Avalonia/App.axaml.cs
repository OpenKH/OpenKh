using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenKh.Common;
using OpenKh.Tools.ModsManager.Avalonia.Services;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using OpenKh.Tools.ModsManager.Avalonia.Views;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Avalonia
{
    public class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            ApplyTheme(ConfigurationService.DarkMode);
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var ui = new AvaloniaUi(desktop);
                UserPrompt.Current = new AvaloniaUserPrompt(ui);
                AppDomain.CurrentDomain.UnhandledException += (_, e) => LogUnhandledException((Exception)e.ExceptionObject);
                // An error a command did not expect is shown, as the Windows app's handlers did, and the app goes on.
                Dispatcher.UIThread.UnhandledException += (_, e) =>
                {
                    e.Handled = true;
                    _ = ShowUnexpectedError(e.Exception, ui);
                };
                var viewModel = new MainViewModel(ui);
                desktop.MainWindow = new MainWindow { DataContext = viewModel };
                desktop.MainWindow.Opened += (_, _) => viewModel.StartUp();
                desktop.Exit += (_, _) => Log.Close();
            }
            base.OnFrameworkInitializationCompleted();
        }

        public static void ApplyTheme(bool dark)
        {
            if (Current != null)
                Current.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        /// <summary>Logs an unexpected error (crash_log.txt) and shows it with the Mods Manager's error titles.</summary>
        public static Task ShowUnexpectedError(Exception exception, IUiServices ui)
        {
            Log.Err("Unexpected error: {0}", exception);
            LogUnhandledException(exception);
            return ui.ShowMessage(exception.Message, ErrorHandling.TitleFor(exception));
        }

        private static void LogUnhandledException(Exception exception)
        {
            // As the Windows app: the error is saved next to the configuration.
            try
            {
                File.AppendAllText(Path.Combine(OpenkhInstallation.Directory, "crash_log.txt"),
                    $"[{DateTime.Now}] Unhandled exception:\n{exception}\n\n");
            }
            catch
            {
                // Nothing else can be done here.
            }
        }
    }
}
