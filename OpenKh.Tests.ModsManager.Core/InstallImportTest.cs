using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class InstallImportTest : IDisposable
    {
        private readonly string _base = Path.Combine(Path.GetTempPath(), $"openkh-import-{Guid.NewGuid():N}");
        private string From => Path.Combine(_base, "old");
        private string To => Path.Combine(_base, "new");

        public InstallImportTest()
        {
            Directory.CreateDirectory(Path.Combine(From, "mods", "Recom", "SomeMod"));
            File.WriteAllText(Path.Combine(From, "mods", "Recom", "SomeMod", "x.bin"), "x");
            File.WriteAllText(Path.Combine(From, "mods-ReCoM.txt"), "SomeMod\r\n");
            File.WriteAllText(Path.Combine(From, "collection-mods-KH2.json"), "{}");
            WriteConfig(@"Z:\home\u\Games\Steam\steamapps\common\KINGDOM HEARTS -HD 1.5+2.5 ReMIX-", "");
        }

        public void Dispose()
        {
            Directory.Delete(_base, true);
            GC.SuppressFinalize(this);
        }

        private void WriteConfig(string pcRelease, string installedMods) =>
            File.WriteAllText(Path.Combine(From, "mods-manager.yml"),
                "wizardVersionNumber: 1\n" +
                "extractedGameDataPath: Z:\\home\\u\\OpenKH\\openkh\\data\n" +
                $"installedModsPath: {installedMods}\n" +
                "installedCollectionsPath: \n" +
                "compiledModPath: \n" +
                "gameEdition: 2\n" +
                $"pcReleaseLocation: {pcRelease}\n" +
                "pcReleaseLocationKH3D: \n" +
                "panaceaInstalled: true\n" +
                "pcVersion: Steam\n" +
                "launchGame: Recom\n");

        private string NewConfig() => File.ReadAllText(Path.Combine(To, "mods-manager.yml"));

        [SkippableFact]
        public void Import_ConvertsZPaths()
        {
            Skip.If(OperatingSystem.IsWindows());
            var result = InstallImport.Run(From, To);
            Assert.Empty(result.Problems);
            var config = NewConfig();
            Assert.Contains("pcReleaseLocation: /home/u/Games/Steam/steamapps/common/KINGDOM HEARTS -HD 1.5+2.5 ReMIX-", config);
            Assert.Contains("extractedGameDataPath: /home/u/OpenKH/openkh/data", config);
            Assert.DoesNotContain("Z:", config);
            Assert.Contains("panaceaInstalled: true", config);
            Assert.Contains("launchGame: Recom", config);
        }

        [SkippableFact]
        public void Import_EmptyModsPath_PointsAtOldMods()
        {
            Skip.If(OperatingSystem.IsWindows());
            InstallImport.Run(From, To);
            var config = NewConfig();
            Assert.Contains($"installedModsPath: {Path.Combine(From, "mods")}", config);
            Assert.Contains($"installedCollectionsPath: {Path.Combine(From, "mods", "collections")}", config);
        }

        [SkippableFact]
        public void Import_EmptyCompiledPath_PointsAtOldModFolder()
        {
            Skip.If(OperatingSystem.IsWindows());
            InstallImport.Run(From, To);
            Assert.Contains($"compiledModPath: {Path.Combine(From, "mod")}", NewConfig());
        }

        [SkippableFact]
        public void Import_CopiesListsNotMods()
        {
            Skip.If(OperatingSystem.IsWindows());
            var result = InstallImport.Run(From, To);
            Assert.Equal("SomeMod\r\n", File.ReadAllText(Path.Combine(To, "mods-ReCoM.txt")));
            Assert.True(File.Exists(Path.Combine(To, "collection-mods-KH2.json")));
            Assert.False(Directory.Exists(Path.Combine(To, "mods")));
            Assert.Contains(Path.Combine(To, "mods-ReCoM.txt"), result.Copied);
        }

        [SkippableFact]
        public void Import_OtherDrive_ReportsProblem()
        {
            Skip.If(OperatingSystem.IsWindows());
            WriteConfig(@"D:\Games\KH", "");
            var result = InstallImport.Run(From, To);
            Assert.Contains(result.Problems, p => p.Contains("pcReleaseLocation") && p.Contains(@"D:\Games\KH"));
            Assert.Matches(@"(?m)^pcReleaseLocation:[ \t]*\r?$", NewConfig());
        }

        [SkippableFact]
        public void Import_EmptyValues_StayAbsentNotEmptyString()
        {
            Skip.If(OperatingSystem.IsWindows());
            InstallImport.Run(From, To);
            var config = NewConfig();
            Assert.Matches(@"(?m)^pcReleaseLocationKH3D:[ \t]*\r?$", config);
            Assert.DoesNotContain("''", config);
        }

        [SkippableFact]
        public void Import_TargetConfigWithoutPaths_IsReplaced()
        {
            Skip.If(OperatingSystem.IsWindows());
            Directory.CreateDirectory(To);
            File.WriteAllText(Path.Combine(To, "mods-manager.yml"), "launchGame: Recom\ngameEdition: 1\n");
            var result = InstallImport.Run(From, To);
            Assert.Empty(result.Problems);
            Assert.Contains("extractedGameDataPath: /home/u/OpenKH/openkh/data", NewConfig());
        }

        [SkippableFact]
        public void Import_ExistingListInTarget_RefusesWithoutWriting()
        {
            Skip.If(OperatingSystem.IsWindows());
            Directory.CreateDirectory(To);
            File.WriteAllText(Path.Combine(To, "mods-ReCoM.txt"), "Other\n");
            var result = InstallImport.Run(From, To);
            Assert.Contains(result.Problems, p => p.Contains("mods-ReCoM.txt"));
            Assert.False(File.Exists(Path.Combine(To, "mods-manager.yml")));
            Assert.Equal("Other\n", File.ReadAllText(Path.Combine(To, "mods-ReCoM.txt")));
        }

        [SkippableFact]
        public void Import_Twice_Refuses()
        {
            Skip.If(OperatingSystem.IsWindows());
            InstallImport.Run(From, To);
            var before = NewConfig();
            var result = InstallImport.Run(From, To);
            Assert.Contains(result.Problems, p => p.Contains("already set up"));
            Assert.Equal(before, NewConfig());
        }
    }
}
