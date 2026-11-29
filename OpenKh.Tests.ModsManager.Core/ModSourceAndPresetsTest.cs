using LibGit2Sharp;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    [Collection("Sequential")]
    public class ModSourceAndPresetsTest : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), $"openkh-source-{Guid.NewGuid():N}");

        public ModSourceAndPresetsTest() => Directory.CreateDirectory(_dir);

        public void Dispose()
        {
            foreach (var file in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(_dir, true);
            foreach (var name in new[] { "test preset", "a+b" })
                File.Delete(Path.Combine(ConfigurationService.PresetPath, name + ".txt"));
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void Links_FromGitRemote()
        {
            Repository.Init(_dir);
            using (var repo = new Repository(_dir))
                repo.Network.Remotes.Add("origin", "https://github.com/SomeAuthor/some-mod/");
            var links = ModSource.Links("SomeAuthor/some-mod", _dir, "ignored");
            Assert.Equal("SomeAuthor", links.Author);
            Assert.Equal("some-mod", links.Name);
            Assert.Equal("https://github.com/SomeAuthor/some-mod", links.SourceUrl);
            Assert.Equal("https://github.com/SomeAuthor/some-mod/issues", links.ReportBugUrl);
            Assert.Equal("https://github.com/SomeAuthor/", links.AuthorUrl);
        }

        [Fact]
        public void Links_LocalMod_UsesMetadataAuthor()
        {
            var links = ModSource.Links("local-mod", _dir, "Someone");
            Assert.Equal("Someone", links.Author);
            Assert.Equal("local-mod", links.Name);
            Assert.Null(links.SourceUrl);
        }

        [Fact]
        public void Presets_SaveListLoadRemove()
        {
            Directory.CreateDirectory(ConfigurationService.PresetPath);
            Assert.Equal("test preset", Presets.Save("test preset", new[] { "a/b", "c" }));
            Assert.Contains("test preset", Presets.List());
            Assert.Equal(new[] { "a/b", "c" }, Presets.Load("test preset"));
            Presets.Remove("test preset");
            Assert.DoesNotContain("test preset", Presets.List());
            Assert.Null(Presets.Load("test preset"));
        }

        [Fact]
        public void Presets_InvalidFileNameCharsBecomePlus() =>
            Assert.Equal("a+b", Presets.Save("a/b", Array.Empty<string>()));
    }
}
