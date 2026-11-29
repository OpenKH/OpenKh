using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    public class PlatformPathsTest
    {
        private const string SteamGame = @"Z:\home\u\Games\Steam\steamapps\common\KINGDOM HEARTS -HD 1.5+2.5 ReMIX-";

        [SkippableFact]
        public void ToPanacea_LinuxPath()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.Equal(@"Z:\home\u\.local\share\openkh\mod", PlatformPaths.ToPanaceaPath("/home/u/.local/share/openkh/mod"));
        }

        [SkippableFact]
        public void ToPanacea_OnWindows_Unchanged()
        {
            Skip.IfNot(OperatingSystem.IsWindows());
            Assert.Equal(@"C:\OpenKh\mod", PlatformPaths.ToPanaceaPath(@"C:\OpenKh\mod"));
        }

        [SkippableFact]
        public void FromWindows_ZDrive()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.True(PlatformPaths.TryFromWindowsPath(@"Z:\home\u\OpenKH\openkh\data", out var native));
            Assert.Equal("/home/u/OpenKH/openkh/data", native);
        }

        [SkippableFact]
        public void FromWindows_ForwardSlashes()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.True(PlatformPaths.TryFromWindowsPath("z:/home/u/x", out var native));
            Assert.Equal("/home/u/x", native);
        }

        [SkippableFact]
        public void FromWindows_NativeUnchanged()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.True(PlatformPaths.TryFromWindowsPath("/home/u/x", out var native));
            Assert.Equal("/home/u/x", native);
        }

        [Fact]
        public void FromWindows_Empty_IsKept()
        {
            Assert.True(PlatformPaths.TryFromWindowsPath("", out var native));
            Assert.Equal("", native);
        }

        [SkippableFact]
        public void FromWindows_OtherDrive_ReturnsFalse()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.False(PlatformPaths.TryFromWindowsPath(@"C:\Games\x", out _));
        }

        [SkippableFact]
        public void RoundTrip_SteamFolderWithSpaces()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.True(PlatformPaths.TryFromWindowsPath(SteamGame, out var native));
            Assert.Equal("/home/u/Games/Steam/steamapps/common/KINGDOM HEARTS -HD 1.5+2.5 ReMIX-", native);
            Assert.Equal(SteamGame, PlatformPaths.ToPanaceaPath(native));
        }
    }
}
