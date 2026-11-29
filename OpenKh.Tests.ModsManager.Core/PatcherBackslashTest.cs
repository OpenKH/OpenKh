using OpenKh.Patcher;
using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Services;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    /// <summary>Mods written on Windows use '\' in mod.yml names and zip entries; on Linux they must make folders.</summary>
    [Collection("Sequential")]
    public class PatcherBackslashTest : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), $"openkh-backslash-{Guid.NewGuid():N}");
        private readonly IUserPrompt _previousPrompt = UserPrompt.Current;

        public PatcherBackslashTest()
        {
            Directory.CreateDirectory(_dir);
            UserPrompt.Current = new RecordingUserPrompt(true);
        }

        public void Dispose()
        {
            UserPrompt.Current = _previousPrompt;
            var modPath = ModsService.GetModPath("bszip");
            if (Directory.Exists(modPath))
                Directory.Delete(modPath, true);
            Directory.Delete(_dir, true);
            GC.SuppressFinalize(this);
        }

        [SkippableFact]
        public void CopyAsset_WithBackslashNames_WritesNestedFolders()
        {
            Skip.If(OperatingSystem.IsWindows());
            var mod = Path.Combine(_dir, "mod");
            Directory.CreateDirectory(Path.Combine(mod, "src", "a", "b"));
            File.WriteAllText(Path.Combine(mod, "src", "a", "b", "c.bin"), "c");
            File.WriteAllText(Path.Combine(mod, "mod.yml"),
                "title: t\nassets:\n- name: a\\b\\c.bin\n  method: copy\n  source:\n  - name: src\\a\\b\\c.bin\n");
            var output = Path.Combine(_dir, "out");

            new PatcherProcessor().Patch(Path.Combine(_dir, "original"), output, Path.Combine(mod, "mod.yml"));

            Assert.Equal("c", File.ReadAllText(Path.Combine(output, "a", "b", "c.bin")));
        }

        [SkippableFact]
        public void PlainZip_WithBackslashEntries_ExtractsNested()
        {
            Skip.If(OperatingSystem.IsWindows());
            var zip = Path.Combine(_dir, "bszip.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var name in new[] { "mod.yml", "src\\d\\e.txt" })
                {
                    using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                    writer.Write(name);
                }
            }

            ModsService.InstallModFromZip(zip);

            Assert.True(File.Exists(Path.Combine(ModsService.GetModPath("bszip"), "src", "d", "e.txt")));
        }
    }
}
