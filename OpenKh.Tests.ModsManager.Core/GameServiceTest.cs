using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class GameServiceTest : IDisposable
    {
        private readonly string _data = Path.Combine(Path.GetTempPath(), $"openkh-data-{Guid.NewGuid():N}");

        public GameServiceTest() => Directory.CreateDirectory(_data);

        public void Dispose()
        {
            Directory.Delete(_data, true);
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void IsPcGameDataFound_EmptyFolder_False() => Assert.False(GameService.IsPcGameDataFound(_data));

        [Theory]
        [InlineData("Recom/SYS")]
        [InlineData("bbs/message")]
        [InlineData("kh3d/setdata")]
        public void IsPcGameDataFound_KnownFolder_True(string folder)
        {
            Directory.CreateDirectory(Path.Combine(_data, folder));
            Assert.True(GameService.IsPcGameDataFound(_data));
        }
    }
}
