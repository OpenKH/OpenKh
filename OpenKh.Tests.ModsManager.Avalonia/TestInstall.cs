using OpenKh.Tools.ModsManager.Services;
using System.Runtime.CompilerServices;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    /// <summary>
    /// The whole test run uses one fresh install folder: Core's configuration is bound to one folder per process.
    /// Tests that change it run in the "Install" collection, one at a time.
    /// </summary>
    public static class TestInstall
    {
        public static string Root { get; } = Path.Combine(Path.GetTempPath(), $"openkh-avalonia-tests-{Guid.NewGuid():N}");

        [ModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory(Root);
            OpenkhInstallation.SetDirectory(Root);
        }

        /// <summary>Adds a mod with a mod.yml (and optional copy assets) to the current game's mods folder.</summary>
        public static string AddMod(string name, string title = null, params (string Asset, string Content)[] files)
        {
            var dir = Path.Combine(ConfigurationService.InstalledModsPath, name);
            Directory.CreateDirectory(dir);
            var yaml = $"title: {title ?? name}\noriginalAuthor: Tester\ndescription: about {name}\nassets:\n";
            foreach (var (asset, content) in files)
            {
                var path = Path.Combine(dir, "src", asset);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, content);
                yaml += $"- name: {asset}\n  method: copy\n  source:\n  - name: src/{asset}\n";
            }
            File.WriteAllText(Path.Combine(dir, "mod.yml"), yaml);
            return dir;
        }

        /// <summary>Deletes a folder, including Git's read-only object files (Windows refuses to delete those).</summary>
        public static void DeleteTree(string path)
        {
            if (!Directory.Exists(path))
                return;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(path, true);
        }

        /// <summary>Removes every mod and enabled list of the current game.</summary>
        public static void Clear()
        {
            DeleteTree(ConfigurationService.InstalledModsPath);
            Directory.CreateDirectory(ConfigurationService.InstalledModsPath);
            ConfigurationService.EnabledMods = Array.Empty<string>();
        }
    }

    [CollectionDefinition("Install", DisableParallelization = true)]
    public class InstallCollection { }
}
