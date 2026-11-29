using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    [Collection("Sequential")]
    public class ErrorHandlingTest : IDisposable
    {
        private readonly IUserPrompt _previousPrompt;
        private readonly RecordingUserPrompt _prompt = new(false);

        public ErrorHandlingTest()
        {
            _previousPrompt = UserPrompt.Current;
            UserPrompt.Current = _prompt;
        }

        public void Dispose()
        {
            UserPrompt.Current = _previousPrompt;
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void Handle_RepositoryNotFound_ShowsRepositoryNotFoundTitle()
        {
            var ex = new RepositoryNotFoundException("someone/missing");
            ErrorHandling.Handle(() => throw ex);
            Assert.Equal(new[] { (ex.Message, "Repository not found") }, _prompt.Errors);
        }

        [Fact]
        public void Handle_OtherException_ShowsGenericErrorTitle()
        {
            ErrorHandling.Handle(() => throw new InvalidOperationException("boom"));
            Assert.Equal(new[] { ("boom", "Generic error") }, _prompt.Errors);
        }

        [Fact]
        public void HandleFunc_ReturnsValue_WhenNothingThrows()
        {
            Assert.Equal(5, ErrorHandling.Handle(() => 5));
            Assert.Empty(_prompt.Errors);
        }

        [Fact]
        public void HandleFunc_ReturnsDefault_OnException()
        {
            Assert.Equal(0, ErrorHandling.Handle<int>(() => throw new Exception("x")));
            Assert.Single(_prompt.Errors);
        }

        [Fact]
        public void TitleFor_MatchesTheWindowsAppTitles()
        {
            Assert.Equal("Repository not found", ErrorHandling.TitleFor(new RepositoryNotFoundException("a/b")));
            Assert.Equal("Generic error", ErrorHandling.TitleFor(new IOException("x")));
        }

        [Fact]
        public void DefaultPrompt_DeclinesAndNeverThrows()
        {
            var p = new DecliningUserPrompt();
            Assert.False(p.AskYesNo("text", "title"));
            p.ShowError("text", "title");
        }
    }
}
