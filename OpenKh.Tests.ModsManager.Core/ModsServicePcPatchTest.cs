using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Services;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    [Collection("Sequential")]
    public class ModsServicePcPatchTest : IDisposable
    {
        private readonly string _inputDir = Path.Combine(Path.GetTempPath(), $"openkh-pcpatch-{Guid.NewGuid():N}");
        private readonly IUserPrompt _previousPrompt = UserPrompt.Current;

        public ModsServicePcPatchTest()
        {
            Directory.CreateDirectory(_inputDir);
            UserPrompt.Current = new RecordingUserPrompt(true);
        }

        public void Dispose()
        {
            UserPrompt.Current = _previousPrompt;
            var modPath = ModsService.GetModPath("t");
            if (Directory.Exists(modPath))
                Directory.Delete(modPath, true);
            Directory.Delete(_inputDir, true);
            GC.SuppressFinalize(this);
        }

        [SkippableFact]
        public void CompPcPatch_ExtractsNestedFolders()
        {
            Skip.If(OperatingSystem.IsWindows());
            var zip = Path.Combine(_inputDir, "t.compcpatch");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var name in new[] { "original/pkg/a/b.bin", "pkg/c.txt" })
                {
                    using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                    writer.Write(name);
                }
            }

            ModsService.InstallModFromZip(zip);

            var modPath = ModsService.GetModPath("t");
            Assert.True(File.Exists(Path.Combine(modPath, "a", "b.bin")));
            Assert.True(File.Exists(Path.Combine(modPath, "c.txt")));
            var yaml = File.ReadAllText(Path.Combine(modPath, "mod.yml"));
            Assert.Contains("a/b.bin", yaml);
            Assert.DoesNotContain("a\\b.bin", yaml);
        }
    }
}
