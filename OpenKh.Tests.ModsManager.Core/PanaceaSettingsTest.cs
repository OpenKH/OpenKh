using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class PanaceaSettingsTest : IDisposable
    {
        private readonly string _game = Path.Combine(Path.GetTempPath(), $"openkh-panacea-{Guid.NewGuid():N}");
        private string SettingsFile => Path.Combine(_game, "panacea_settings.txt");

        public PanaceaSettingsTest() => Directory.CreateDirectory(_game);

        public void Dispose()
        {
            Directory.Delete(_game, true);
            GC.SuppressFinalize(this);
        }

        private string[] Lines() => File.ReadAllText(SettingsFile).Split("\r\n", StringSplitOptions.None)
            .Where(l => l.Length > 0).ToArray();

        [Fact]
        public void PrepareLaunch_NewFile_WritesModPathConsoleAndQuickLaunch()
        {
            PanaceaSettings.PrepareLaunch(_game, @"Z:\m", "Recom");
            Assert.Equal(new[] { @"mod_path=Z:\m", "show_console=False", "quick_launch=Recom" }, Lines());
        }

        [Fact]
        public void PrepareLaunch_Twice_KeepsOneQuickLaunch()
        {
            PanaceaSettings.PrepareLaunch(_game, @"Z:\m", "Recom");
            PanaceaSettings.PrepareLaunch(_game, @"Z:\m", "kh1");
            Assert.Equal(new[] { @"mod_path=Z:\m", "show_console=False", "quick_launch=kh1" }, Lines());
        }

        [Fact]
        public void Update_RemovesExistingDuplicateQuickLaunch()
        {
            File.WriteAllText(SettingsFile, "mod_path=Z:\\m\nshow_console=False\n\nquick_launch=kh1\nquick_launch=Recom\nquick_launch=Recom\n");
            PanaceaSettings.Update(_game, new[] { ("quick_launch", "Recom") });
            Assert.Equal(1, Lines().Count(l => l.StartsWith("quick_launch=")));
            Assert.Contains("quick_launch=Recom", Lines());
        }

        [Fact]
        public void UnknownKeysAndCommentsKept()
        {
            File.WriteAllText(SettingsFile, "mod_path=Z:\\old\r\ndev_path=Z:\\dev\r\n; a comment\r\n\r\nlua_extra=1\r\n");
            PanaceaSettings.Update(_game, new[] { ("mod_path", @"Z:\new"), ("quick_menu", "True") });
            Assert.Equal("mod_path=Z:\\new\r\ndev_path=Z:\\dev\r\n; a comment\r\n\r\nlua_extra=1\r\nquick_menu=True\r\n",
                File.ReadAllText(SettingsFile));
        }

        [Fact]
        public void Update_ReplacesValueInPlace()
        {
            File.WriteAllText(SettingsFile, "a=1\r\nshow_console=False\r\nb=2\r\n");
            PanaceaSettings.Update(_game, new[] { ("show_console", "True") });
            Assert.Equal("a=1\r\nshow_console=True\r\nb=2\r\n", File.ReadAllText(SettingsFile));
        }

        [SkippableFact]
        public void ModPathFor_OnLinux_IsZPath()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.Equal(@"Z:\home\u\.local\share\openkh\mod", PanaceaSettings.ModPathFor("/home/u/.local/share/openkh/mod/Recom"));
        }
    }
}
