using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class SteamLibraryTest : IDisposable
    {
        private readonly string _base = Path.Combine(Path.GetTempPath(), $"openkh-steam-{Guid.NewGuid():N}");
        private string Root => Path.Combine(_base, "Steam");
        private string Library2 => Path.Combine(_base, "Games", "Steam");
        private const string OwnersOption =
            "WINEDLLOVERRIDES=\\\"version=n,b;DINPUT8=n,b\\\" PROTON_ENABLE_WAYLAND=1 PROTON_LOG=1 %command% -reboot=true";

        public SteamLibraryTest()
        {
            Directory.CreateDirectory(Path.Combine(Root, "steamapps"));
            File.WriteAllText(Path.Combine(Root, "steamapps", "libraryfolders.vdf"),
                "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + Root + "\"\n\t}\n" +
                "\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + Library2 + "\"\n\t}\n}\n");
        }

        public void Dispose()
        {
            Directory.Delete(_base, true);
            GC.SuppressFinalize(this);
        }

        private string MakeGame(string library, string folder, bool withSteamApi = true)
        {
            var path = Path.Combine(library, "steamapps", "common", folder);
            Directory.CreateDirectory(path);
            if (withSteamApi)
                File.WriteAllText(Path.Combine(path, "steam_api64.dll"), "");
            return path;
        }

        private void WriteLocalConfig(string launchOptions)
        {
            var dir = Path.Combine(Root, "userdata", "12345", "config");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "localconfig.vdf"),
                "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n" +
                "\t\t\t\t\t\"2552440\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"other\"\n\t\t\t\t\t}\n" +
                "\t\t\t\t\t\"2552430\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LastPlayed\"\t\t\"1\"\n\t\t\t\t\t\t\"2552430_eula_1\"\t\t\"0\"\n" +
                "\t\t\t\t\t\t\"cloud\"\n\t\t\t\t\t\t{\n\t\t\t\t\t\t\t\"last_sync_state\"\t\t\"synchronized\"\n\t\t\t\t\t\t}\n" +
                (launchOptions == null ? "" : "\t\t\t\t\t\t\"LaunchOptions\"\t\t\"" + launchOptions + "\"\n") +
                "\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n");
        }

        [Fact]
        public void FindGames_FromLibraryFolders()
        {
            var kh = MakeGame(Library2, "KINGDOM HEARTS -HD 1.5+2.5 ReMIX-");
            (string kh1525, string kh28) = SteamLibrary.FindGames(new[] { Root });
            Assert.Equal(kh, kh1525);
            Assert.Null(kh28);
        }

        [Fact]
        public void FindGames_IgnoresFolderWithoutSteamApi()
        {
            MakeGame(Root, "KINGDOM HEARTS HD 2.8 Final Chapter Prologue", withSteamApi: false);
            Assert.Equal(((string)null, (string)null), SteamLibrary.FindGames(new[] { Root }));
        }

        [Fact]
        public void FindGames_NoLibraryFile_Throws() =>
            Assert.Throws<FileNotFoundException>(() => SteamLibrary.FindGames(new[] { Path.Combine(_base, "none") }));

        [Fact]
        public void LaunchOptions_ReadsApp2552430()
        {
            WriteLocalConfig(OwnersOption);
            Assert.Equal(OwnersOption.Replace("\\\"", "\""), SteamLibrary.LaunchOptions(new[] { Root }, "2552430"));
            Assert.Equal("other", SteamLibrary.LaunchOptions(new[] { Root }, "2552440"));
        }

        [Fact]
        public void LaunchOptions_None_IsNull()
        {
            WriteLocalConfig(null);
            Assert.Null(SteamLibrary.LaunchOptions(new[] { Root }, "2552430"));
        }

        [Fact]
        public void LoadsProxy_AcceptsOwnersOption() =>
            Assert.True(SteamLibrary.LoadsProxy(OwnersOption.Replace("\\\"", "\""), "version.dll"));

        [Theory]
        [InlineData(null)]
        [InlineData("%command%")]
        [InlineData("WINEDLLOVERRIDES=\"dinput8=n,b\" %command%")]
        [InlineData("WINEDLLOVERRIDES=\"version=b,n\" %command%")]
        public void LoadsProxy_FalseWithoutOverride(string options) =>
            Assert.False(SteamLibrary.LoadsProxy(options, "version.dll"));

        [Fact]
        public void LoadsProxy_Dbghelp() =>
            Assert.True(SteamLibrary.LoadsProxy("WINEDLLOVERRIDES=\"dbghelp=n\" %command%", "DBGHELP.dll"));

        [Fact]
        public void NeededLaunchOption_ForVersion() =>
            Assert.Equal("WINEDLLOVERRIDES=\"version=n,b\" %command%", SteamLibrary.NeededLaunchOption("version.dll"));

        [Fact]
        public void DetectionReport_UsesTheWindowsAppTexts()
        {
            Assert.Equal(("Kingdom Hearts HD 1.5+2.5: FOUND\nKingdom Hearts HD 2.8: FOUND", "Success"), SteamLibrary.DetectionReport("a", "b"));
            Assert.Equal("Failure", SteamLibrary.DetectionReport(null, null).Title);
        }
    }
}
