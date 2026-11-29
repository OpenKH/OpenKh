using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Exceptions;
using OpenKh.Tools.ModsManager.Services;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    /// <summary>Installing a mod whose folder already exists asks before overwriting it.</summary>
    [Collection("Sequential")]
    public class ModsServiceOverwriteTest : IDisposable
    {
        private readonly IUserPrompt _previousPrompt;
        private readonly bool _previousOverwrite;
        private readonly string _inputDir;

        public ModsServiceOverwriteTest()
        {
            _previousPrompt = UserPrompt.Current;
            _previousOverwrite = ModsService.OverwriteMod;
            ModsService.OverwriteMod = false;
            _inputDir = Path.Combine(Path.GetTempPath(), $"openkh-overwrite-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_inputDir);
        }

        public void Dispose()
        {
            UserPrompt.Current = _previousPrompt;
            ModsService.OverwriteMod = _previousOverwrite;
            foreach (var name in new[] { "ovwlua", "ovwzip" })
            {
                var path = ModsService.GetModPath(name);
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            Directory.Delete(_inputDir, true);
            GC.SuppressFinalize(this);
        }

        private static string Question(string name) =>
            $"A mod with the name '{name}' already exists. Do you want to overwrite the mod install.";

        private string WriteLua()
        {
            var lua = Path.Combine(_inputDir, "ovwlua.lua");
            File.WriteAllText(lua, "LUAGUI_NAME = \"Overwrite test\"");
            return lua;
        }

        private string WriteZip()
        {
            var zip = Path.Combine(_inputDir, "ovwzip.zip");
            using var archive = ZipFile.Open(zip, ZipArchiveMode.Create);
            using var writer = new StreamWriter(archive.CreateEntry("mod.yml").Open());
            writer.Write("title: Overwrite test");
            return zip;
        }

        private static string InstalledLua() =>
            File.ReadAllText(Path.Combine(ModsService.GetModPath("ovwlua"), "ovwlua.lua"));

        [Fact]
        public void LuaReinstall_Declined_Throws_AndKeepsTheOldFiles()
        {
            var lua = WriteLua();
            UserPrompt.Current = new RecordingUserPrompt(true);
            ModsService.InstallModFromLua(lua);
            File.WriteAllText(lua, "-- v2");

            var prompt = new RecordingUserPrompt(false);
            UserPrompt.Current = prompt;
            Assert.Throws<ModAlreadyExistsExceptions>(() => ModsService.InstallModFromLua(lua));

            Assert.Equal(new[] { (Question("ovwlua"), "Warning") }, prompt.Questions);
            Assert.DoesNotContain("-- v2", InstalledLua());
            Assert.False(ModsService.OverwriteMod);
        }

        [Fact]
        public void LuaReinstall_Accepted_ReplacesFiles_AndSetsOverwriteMod()
        {
            var lua = WriteLua();
            UserPrompt.Current = new RecordingUserPrompt(true);
            ModsService.InstallModFromLua(lua);
            File.WriteAllText(lua, "-- v2");

            var prompt = new RecordingUserPrompt(true);
            UserPrompt.Current = prompt;
            ModsService.InstallModFromLua(lua);

            Assert.Equal(new[] { (Question("ovwlua"), "Warning") }, prompt.Questions);
            Assert.Equal("-- v2", InstalledLua());
            Assert.True(ModsService.OverwriteMod);
        }

        [Fact]
        public void ZipReinstall_Declined_Throws()
        {
            var zip = WriteZip();
            UserPrompt.Current = new RecordingUserPrompt(true);
            ModsService.InstallModFromZip(zip);

            var prompt = new RecordingUserPrompt(false);
            UserPrompt.Current = prompt;
            Assert.Throws<ModAlreadyExistsExceptions>(() => ModsService.InstallModFromZip(zip));

            Assert.Equal(new[] { (Question("ovwzip"), "Warning") }, prompt.Questions);
            Assert.True(File.Exists(Path.Combine(ModsService.GetModPath("ovwzip"), "mod.yml")));
        }
    }
}
