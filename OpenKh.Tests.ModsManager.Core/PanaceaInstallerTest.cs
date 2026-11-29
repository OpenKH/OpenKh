using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class PanaceaInstallerTest : IDisposable
    {
        private readonly string _base = Path.Combine(Path.GetTempPath(), $"openkh-panacea-inst-{Guid.NewGuid():N}");
        private string Source => Path.Combine(_base, "app");
        private string Game => Path.Combine(_base, "game");
        private string Game2 => Path.Combine(_base, "game28");

        public PanaceaInstallerTest()
        {
            Directory.CreateDirectory(Source);
            Directory.CreateDirectory(Game);
            Directory.CreateDirectory(Game2);
            File.WriteAllText(Path.Combine(Source, PanaceaInstaller.DllName), "panacea v2");
            foreach (var dependency in PanaceaInstaller.Dependencies)
                File.WriteAllText(Path.Combine(Source, dependency), dependency);
        }

        public void Dispose()
        {
            Directory.Delete(_base, true);
            GC.SuppressFinalize(this);
        }

        private string InGame(params string[] parts) => Path.Combine(new[] { Game }.Concat(parts).ToArray());

        [Fact]
        public void Dependencies_AreTheThirteenDlls() => Assert.Equal(13, PanaceaInstaller.Dependencies.Length);

        [Fact]
        public void Install_OnLinux_CopiesAsVersionDll()
        {
            File.WriteAllText(InGame("DBGHELP.dll"), "old");
            PanaceaInstaller.Install(Game, Source, windows: false);
            Assert.Equal("panacea v2", File.ReadAllText(InGame("version.dll")));
            Assert.False(File.Exists(InGame("DBGHELP.dll")));
            Assert.All(PanaceaInstaller.Dependencies, d => Assert.True(File.Exists(InGame("dependencies", d))));
        }

        [Fact]
        public void Install_OnWindows_CopiesAsDbghelp()
        {
            PanaceaInstaller.Install(Game, Source, windows: true);
            Assert.True(File.Exists(InGame("DBGHELP.dll")));
            Assert.False(File.Exists(InGame("version.dll")));
        }

        [Fact]
        public void Install_MissingDependency_RollsBack()
        {
            File.Delete(Path.Combine(Source, PanaceaInstaller.Dependencies[5]));
            Assert.Throws<PanaceaDependencyMissingException>(() => PanaceaInstaller.Install(Game, Source, windows: false));
            Assert.False(File.Exists(InGame("version.dll")));
            Assert.False(File.Exists(InGame("dependencies", PanaceaInstaller.Dependencies[0])));
        }

        [Fact]
        public void SameDllUnderVersionName_IsInstalled()
        {
            File.WriteAllText(InGame("version.dll"), "panacea v2");
            Assert.True(PanaceaInstaller.IsInstalled(Game, Path.Combine(Source, PanaceaInstaller.DllName)));
        }

        [Fact]
        public void DifferentDll_IsNotInstalled()
        {
            File.WriteAllText(InGame("version.dll"), "panacea v1");
            Assert.False(PanaceaInstaller.IsInstalled(Game, Path.Combine(Source, PanaceaInstaller.DllName)));
        }

        [Fact]
        public void NoProxy_IsNotInstalled() =>
            Assert.False(PanaceaInstaller.IsInstalled(Game, Path.Combine(Source, PanaceaInstaller.DllName)));

        [Fact]
        public void MissingBundledDll_CountsAsInstalled() =>
            Assert.True(PanaceaInstaller.IsInstalled(Game, Path.Combine(Source, "missing.dll")));

        [Fact]
        public void Remove_DeletesEverything()
        {
            PanaceaInstaller.Install(Game, Source, windows: false);
            File.WriteAllText(InGame("panacea_settings.txt"), "mod_path=x");
            PanaceaInstaller.Remove(Game);
            Assert.False(File.Exists(InGame("version.dll")));
            Assert.False(File.Exists(InGame("panacea_settings.txt")));
            Assert.All(PanaceaInstaller.Dependencies, d => Assert.False(File.Exists(InGame("dependencies", d))));
        }

        [Fact]
        public void WriteInitialSettings_BothFolders_KeepsOtherKeys()
        {
            File.WriteAllText(InGame("panacea_settings.txt"), "mod_path=old\r\ndev_path=Z:\\dev\r\n");
            PanaceaInstaller.WriteInitialSettings(new[] { Game, Game2, Path.Combine(_base, "missing") }, @"Z:\m");
            Assert.Equal("mod_path=Z:\\m\r\ndev_path=Z:\\dev\r\nshow_console=False\r\n", File.ReadAllText(InGame("panacea_settings.txt")));
            Assert.Equal("mod_path=Z:\\m\r\nshow_console=False\r\n", File.ReadAllText(Path.Combine(Game2, "panacea_settings.txt")));
            Assert.False(Directory.Exists(Path.Combine(_base, "missing")));
        }
    }
}
