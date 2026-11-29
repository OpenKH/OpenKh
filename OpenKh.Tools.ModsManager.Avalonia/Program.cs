using Avalonia;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.IO;

namespace OpenKh.Tools.ModsManager.Avalonia
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // The install folder is bound before anything reads the configuration.
            var cliDir = OptionValue(args, "--openkh-dir");
            OpenkhInstallation.SetDirectory(OpenkhInstallation.ResolveDirectory(
                cliDir,
                Environment.GetEnvironmentVariable("OPENKH_DIR"),
                AppContext.BaseDirectory,
                OperatingSystem.IsWindows(),
                Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
            Directory.CreateDirectory(OpenkhInstallation.Directory);
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();

        private static string OptionValue(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                    return args[i + 1];
            }
            return null;
        }
    }
}
