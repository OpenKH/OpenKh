using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class LuaBackendTomlTest
    {
        // The layout of LuaBackend.toml as released (Windows game_docs active, Steam's commented).
        private const string Default =
            "[kh1]\nscripts = [{ path = \"scripts/kh1/\", relative = true }]\nbase = 0x3A0606\n" +
            "game_docs = \"KINGDOM HEARTS HD 1.5+2.5 ReMIX\"\n# game_docs = \"My Games/KINGDOM HEARTS HD 1.5+2.5 ReMIX\"\n\n" +
            "[recom]\nscripts = [{ path = \"scripts/recom/\", relative = true }]\nbase = 0x0\n" +
            "game_docs = \"KINGDOM HEARTS HD 1.5+2.5 ReMIX\"\n# game_docs = \"My Games/KINGDOM HEARTS HD 1.5+2.5 ReMIX\"\n\n" +
            "[kh3d]\nscripts = [{ path = \"scripts/kh3d/\", relative = true }]\n" +
            "game_docs = \"KINGDOM HEARTS HD 2.8 Final Chapter Prologue\"\n# game_docs = \"My Games/KINGDOM HEARTS HD 2.8 Final Chapter Prologue\"\n";

        [Fact]
        public void AddScriptPath_InsertsAfterTheFirstEntry()
        {
            var toml = LuaBackendToml.AddScriptPath(Default, "recom", "Z:/m/Recom/scripts");
            Assert.Contains("[recom]\nscripts = [{ path = \"scripts/recom/\", relative = true }, {path = \"Z:/m/Recom/scripts\" , relative = false}]\n", toml);
            Assert.Contains("[kh1]\nscripts = [{ path = \"scripts/kh1/\", relative = true }]\n", toml);
        }

        [Fact]
        public void AddScriptPath_WorksWhenFirstEntryIsNotRelative()
        {
            var toml = Default.Replace("scripts/recom/\", relative = true", "scripts/recom/\", relative = false");
            Assert.Contains("relative = false }, {path = \"Z:/m/Recom/scripts\" , relative = false}]\nbase",
                LuaBackendToml.AddScriptPath(toml, "recom", "Z:/m/Recom/scripts"));
        }

        [Fact]
        public void ReplaceScriptPaths_RewritesLine()
        {
            var toml = LuaBackendToml.AddScriptPath(Default, "kh1", "Z:/old/kh1/scripts");
            toml = LuaBackendToml.ReplaceScriptPaths(toml, "kh1", "Z:/new/kh1/scripts");
            Assert.Contains("[kh1]\nscripts = [{ path = \"scripts/kh1/\", relative = true }, {path = \"Z:/new/kh1/scripts\" , relative = false}]\nbase", toml);
            Assert.DoesNotContain("Z:/old", toml);
        }

        [Fact]
        public void HasOpenkhPath_FindsModGameScripts()
        {
            Assert.False(LuaBackendToml.HasOpenkhPath(Default, "Recom"));
            Assert.True(LuaBackendToml.HasOpenkhPath(LuaBackendToml.AddScriptPath(Default, "recom", "Z:/x/mod/Recom/scripts"), "Recom"));
        }

        [Fact]
        public void UseSteamDocs_SwapsComments()
        {
            var toml = LuaBackendToml.UseSteamDocs(Default);
            Assert.Contains("# game_docs = \"KINGDOM HEARTS HD 1.5+2.5 ReMIX\"\ngame_docs = \"My Games/KINGDOM HEARTS HD 1.5+2.5 ReMIX\"", toml);
            Assert.Contains("# game_docs = \"KINGDOM HEARTS HD 2.8 Final Chapter Prologue\"\ngame_docs = \"My Games/KINGDOM HEARTS HD 2.8 Final Chapter Prologue\"", toml);
            Assert.Equal(toml, LuaBackendToml.UseSteamDocs(toml));
        }

        [Fact]
        public void Normalize_TurnsBackslashesIntoSlashes() =>
            Assert.Equal("a/b/c", LuaBackendToml.Normalize("a\\b\\\\c".Replace("\\\\", "\\")));

        [SkippableFact]
        public void ScriptPath_OnLinux_IsZPath()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.Equal("Z:/home/u/OpenKH/openkh/mod/Recom/scripts",
                LuaBackendToml.ScriptPathFor("/home/u/OpenKH/openkh/mod/Recom", "Recom"));
        }

        [Fact]
        public void Games_MapSectionsFoldersAndNames()
        {
            Assert.Equal(new[] { "kh1", "kh2", "bbs", "recom", "kh3d" }, LuaBackendToml.Games.Select(g => g.Section));
            Assert.Equal(new[] { "kh1", "kh2", "bbs", "Recom", "kh3d" }, LuaBackendToml.Games.Select(g => g.Folder));
            Assert.Equal(new[] { "KH1", "KH2", "BBS", "ReCoM", "KH3D" }, LuaBackendToml.Games.Select(g => g.Display));
        }

        [Fact]
        public void Installer_IsInstalledAndRemove()
        {
            var game = Path.Combine(Path.GetTempPath(), $"openkh-lua-{Guid.NewGuid():N}");
            Directory.CreateDirectory(game);
            try
            {
                Assert.False(LuaBackendInstaller.IsInstalled(game));
                File.WriteAllText(Path.Combine(game, "LuaBackend.dll"), "");
                File.WriteAllText(Path.Combine(game, "LuaBackend.toml"), Default);
                Assert.True(LuaBackendInstaller.IsInstalled(game));
                LuaBackendInstaller.Remove(game);
                Assert.False(File.Exists(Path.Combine(game, "LuaBackend.dll")));
                Assert.False(File.Exists(Path.Combine(game, "LuaBackend.toml")));
            }
            finally
            {
                Directory.Delete(game, true);
            }
        }

        [Fact]
        public void Installer_Place_MovesDbghelpAsLuaBackend()
        {
            var root = Path.Combine(Path.GetTempPath(), $"openkh-lua-{Guid.NewGuid():N}");
            var extracted = Path.Combine(root, "x");
            var game = Path.Combine(root, "game");
            Directory.CreateDirectory(extracted);
            Directory.CreateDirectory(game);
            try
            {
                File.WriteAllText(Path.Combine(extracted, "DBGHELP.dll"), "lua");
                File.WriteAllText(Path.Combine(extracted, "LuaBackend.toml"), "a\\b");
                LuaBackendInstaller.Place(extracted, game);
                Assert.Equal("lua", File.ReadAllText(Path.Combine(game, "LuaBackend.dll")));
                Assert.Equal("a/b", File.ReadAllText(Path.Combine(game, "LuaBackend.toml")));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
    
        [SkippableFact]
        public void Configure_Install_AddsTickedGamesOfTheCollection()
        {
            Skip.If(OperatingSystem.IsWindows());
            var toml = LuaBackendToml.Configure(Default, new[] { "Recom", "kh3d" }, collection28: false, reconfigure: false,
                "/m/mod/Recom", _ => throw new Exception("not asked on install"), steam: false);
            Assert.Contains("{path = \"Z:/m/mod/Recom/scripts\" , relative = false}", toml);
            Assert.DoesNotContain("mod/kh3d/scripts", toml);
        }

        [SkippableFact]
        public void Configure_Reconfigure_AsksWhenAlreadySet_AndKeepsOnNo()
        {
            Skip.If(OperatingSystem.IsWindows());
            var configured = LuaBackendToml.AddScriptPath(Default, "recom", "Z:/old/mod/Recom/scripts");
            var asked = new List<string>();
            var kept = LuaBackendToml.Configure(configured, new[] { "Recom" }, false, true, "/new/mod/Recom", d => { asked.Add(d); return false; }, false);
            Assert.Equal(new[] { "ReCoM" }, asked);
            Assert.Contains("Z:/old/mod/Recom/scripts", kept);
            var replaced = LuaBackendToml.Configure(configured, new[] { "Recom" }, false, true, "/new/mod/Recom", _ => true, true);
            Assert.Contains("Z:/new/mod/Recom/scripts", replaced);
            Assert.DoesNotContain("Z:/old", replaced);
            Assert.Contains("\ngame_docs = \"My Games/KINGDOM HEARTS HD 1.5+2.5 ReMIX\"", replaced);
        }
    }
}
