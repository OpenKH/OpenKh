using OpenKh.Tools.ModsManager.Avalonia;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager.Avalonia
{
    [Collection("Install")]
    public class UnhandledErrorTest
    {
        [Fact]
        public async Task UnexpectedError_IsShownAndLogged_NotFatal()
        {
            var ui = new FakeUi();
            var crashLog = Path.Combine(OpenkhInstallation.Directory, "crash_log.txt");
            File.Delete(crashLog);
            await App.ShowUnexpectedError(new IOException("disk full"), ui);
            Assert.Equal(("disk full", "Generic error"), ui.Messages.Single());
            Assert.Contains("disk full", File.ReadAllText(crashLog));
        }

        [Fact]
        public async Task UnexpectedRepositoryError_UsesItsTitle()
        {
            var ui = new FakeUi();
            await App.ShowUnexpectedError(new RepositoryNotFoundException("a/b"), ui);
            Assert.Equal("Repository not found", ui.Messages.Single().Title);
        }
    }
}
