using System.Diagnostics;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    /// <summary>
    /// Runs the built openkh-mods as a child process with its own install root, so every case starts from a
    /// fresh ConfigurationService.
    /// </summary>
    public class CliTest : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), $"openkh-cli-{Guid.NewGuid():N}");

        public CliTest() => Directory.CreateDirectory(_root);

        public void Dispose()
        {
            Directory.Delete(_root, true);
            GC.SuppressFinalize(this);
        }

        private static string CliDll => Path.Combine(
            AppContext.BaseDirectory.Replace("OpenKh.Tests.ModsManager.Core", "OpenKh.Command.ModsManager"),
            "openkh-mods.dll");

        private (int Exit, string Out, string Err) Run(params string[] args)
        {
            var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(CliDll);
            start.ArgumentList.Add("--openkh-dir");
            start.ArgumentList.Add(_root);
            foreach (var arg in args)
                start.ArgumentList.Add(arg);
            start.Environment["DOTNET_ROLL_FORWARD"] = "Major";
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            Assert.True(process.WaitForExit(60_000), "openkh-mods did not finish in 60 s");
            return (process.ExitCode, output.Result, error.Result);
        }

        private string AddMod(string game, string name, params (string Asset, string Content)[] files)
        {
            var dir = Path.Combine(_root, "mods", game, name);
            Directory.CreateDirectory(dir);
            var yaml = "title: " + name + "\nassets:\n";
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

        private string[] EnabledReCoM() => File.ReadAllLines(Path.Combine(_root, "mods-ReCoM.txt"));

        [Fact]
        public void FreshInstall_ListIsEmpty()
        {
            var (exit, output, _) = Run("list", "--game", "recom");
            Assert.Equal(0, exit);
            Assert.Contains("no mods", output);
        }

        [Fact]
        public void FreshInstall_LaunchExplainsMissingGamePath()
        {
            var (exit, _, error) = Run("launch", "--game", "recom", "--dry-run");
            Assert.Equal(1, exit);
            Assert.Contains("the game folder is not set", error);
            Assert.DoesNotContain("   at ", error);
        }

        [Fact]
        public void GameNames_MapToInstallFolders()
        {
            AddMod("Recom", "m");
            var (exit, output, _) = Run("list", "--game", "RECOM");
            Assert.Equal(0, exit);
            Assert.Contains("[ ] m", output);
        }

        [Fact]
        public void UnknownGame_ListsTheFive()
        {
            var (exit, _, error) = Run("list", "--game", "kh4");
            Assert.Equal(1, exit);
            foreach (var game in new[] { "kh1", "kh2", "bbs", "recom", "kh3d" })
                Assert.Contains(game, error);
        }

        [Fact]
        public void EnableDisableOrder_WritesEnabledList()
        {
            AddMod("Recom", "a");
            AddMod("Recom", "b");
            AddMod("Recom", "c");
            Assert.Equal(0, Run("enable", "--game", "recom", "a", "b", "c").Exit);
            Assert.Equal(new[] { "a", "b", "c" }, EnabledReCoM());
            Assert.Equal(0, Run("order", "--game", "recom", "c", "1").Exit);
            Assert.Equal(new[] { "c", "a", "b" }, EnabledReCoM());
            Assert.Equal(0, Run("disable", "--game", "recom", "a").Exit);
            Assert.Equal(new[] { "c", "b" }, EnabledReCoM());
            var (_, output, _) = Run("list", "--game", "recom");
            Assert.Equal(new[] { "[x] c", "[x] b", "[ ] a" }, output.Trim().Split('\n').Select(l => l.Trim()));
        }

        [Fact]
        public void Enable_UnknownMod_Fails()
        {
            AddMod("Recom", "alpha");
            var (exit, _, error) = Run("enable", "--game", "recom", "alpah");
            Assert.Equal(1, exit);
            Assert.Contains("alpha", error);
        }

        [Fact]
        public void Build_CopyAssets_WritesOutput()
        {
            AddMod("Recom", "fixture", ("dll/x.dll", "dll"), ("scripts/a/b.lua", "lua"));
            Run("enable", "--game", "recom", "fixture");
            var (exit, output, error) = Run("build", "--game", "recom");
            Assert.True(exit == 0, error);
            Assert.Contains("built 1 mod", output);
            Assert.Equal("dll", File.ReadAllText(Path.Combine(_root, "mod", "Recom", "dll", "x.dll")));
            Assert.Equal("lua", File.ReadAllText(Path.Combine(_root, "mod", "Recom", "scripts", "a", "b.lua")));
        }

        [SkippableFact]
        public void Launch_DryRun_WritesPanaceaSettingsOnce()
        {
            Skip.If(OperatingSystem.IsWindows());
            var game = Path.Combine(_root, "game");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(_root, "mods-manager.yml"),
                $"pcReleaseLocation: {game}\npanaceaInstalled: true\npcVersion: Steam\ngameEdition: 2\n");
            Assert.Equal(0, Run("launch", "--game", "recom", "--dry-run").Exit);
            var (exit, output, _) = Run("launch", "--game", "recom", "--dry-run");
            Assert.Equal(0, exit);
            Assert.Contains("steam://rungameid/2552430", output);
            var lines = File.ReadAllLines(Path.Combine(game, "panacea_settings.txt"));
            Assert.Single(lines, l => l == "quick_launch=Recom");
            Assert.Contains("mod_path=Z:" + Path.Combine(_root, "mod").Replace('/', '\\'), lines);
        }

        [Fact]
        public void Install_Zip_WithYes()
        {
            var zip = Path.Combine(_root, "zipped.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(archive.CreateEntry("mod.yml").Open()))
                writer.Write("title: zipped");
            Run("list", "--game", "recom");
            var (exit, _, error) = Run("install", "--game", "recom", zip, "--yes");
            Assert.True(exit == 0, error);
            Assert.True(File.Exists(Path.Combine(_root, "mods", "Recom", "zipped", "mod.yml")));
        }

        [Fact]
        public void Build_NothingEnabled_Fails()
        {
            AddMod("Recom", "notenabled");
            var (exit, _, error) = Run("build", "--game", "recom");
            Assert.Equal(1, exit);
            Assert.Contains("no enabled mods", error);
        }

        [SkippableFact]
        public void ListBeforeImport_DoesNotBlockImport()
        {
            Skip.If(OperatingSystem.IsWindows());
            var old = Path.Combine(_root, "old");
            Directory.CreateDirectory(Path.Combine(old, "mods", "Recom", "OldMod"));
            File.WriteAllText(Path.Combine(old, "mods", "Recom", "OldMod", "mod.yml"), "title: old");
            File.WriteAllText(Path.Combine(old, "mods-ReCoM.txt"), "OldMod\r\n");
            File.WriteAllText(Path.Combine(old, "mods-manager.yml"), "installedModsPath: \nlaunchGame: Recom\n");
            Run("list", "--game", "recom");
            var (exit, _, error) = Run("import", "--from", old);
            Assert.True(exit == 0, error);
            Assert.Contains("[x] OldMod", Run("list", "--game", "recom").Out);
        }

        [SkippableFact]
        public void Import_ThenList()
        {
            Skip.If(OperatingSystem.IsWindows());
            var old = Path.Combine(_root, "old");
            Directory.CreateDirectory(Path.Combine(old, "mods", "Recom", "OldMod"));
            File.WriteAllText(Path.Combine(old, "mods", "Recom", "OldMod", "mod.yml"), "title: old");
            File.WriteAllText(Path.Combine(old, "mods-ReCoM.txt"), "OldMod\r\n");
            File.WriteAllText(Path.Combine(old, "mods-manager.yml"),
                "extractedGameDataPath: Z:\\tmp\\data\ninstalledModsPath: \ncompiledModPath: \nlaunchGame: Recom\n");
            var fresh = Path.Combine(_root, "new");
            var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { CliDll, "--openkh-dir", fresh, "import", "--from", old })
                start.ArgumentList.Add(a);
            start.Environment["DOTNET_ROLL_FORWARD"] = "Major";
            using (var p = Process.Start(start)!) { p.WaitForExit(60_000); Assert.Equal(0, p.ExitCode); }
            start.ArgumentList.Clear();
            foreach (var a in new[] { CliDll, "--openkh-dir", fresh, "list", "--game", "recom" })
                start.ArgumentList.Add(a);
            using var list = Process.Start(start)!;
            var output = list.StandardOutput.ReadToEnd();
            list.WaitForExit(60_000);
            Assert.Contains("[x] OldMod", output);
        }
    }
}
