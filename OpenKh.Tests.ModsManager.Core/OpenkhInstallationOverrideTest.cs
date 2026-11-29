using OpenKh.Tools.ModsManager.Services;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    [Collection("Sequential")]
    public class OpenkhInstallationOverrideTest
    {
        [Fact]
        public void ResolveDirectory_CliWins() =>
            Assert.Equal(Path.GetFullPath("/cli"), OpenkhInstallation.ResolveDirectory("/cli", "/env", "/x/Apps", false, "/d", "/h"));

        [Fact]
        public void ResolveDirectory_EnvWhenNoCli() =>
            Assert.Equal(Path.GetFullPath("/env"), OpenkhInstallation.ResolveDirectory("", "/env", "/x/Apps", false, "/d", "/h"));

        [SkippableFact]
        public void ResolveDirectory_LinuxDefaultIsXdgData()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.Equal("/d/openkh", OpenkhInstallation.ResolveDirectory("", "", "/x/Apps", false, "/d", "/h"));
        }

        [SkippableFact]
        public void ResolveDirectory_LinuxDefaultWithoutXdg()
        {
            Skip.If(OperatingSystem.IsWindows());
            Assert.Equal("/h/.local/share/openkh", OpenkhInstallation.ResolveDirectory(null, null, "/x/Apps", false, null, "/h"));
        }

        [SkippableFact]
        public void ResolveDirectory_WindowsUsesAppsRule()
        {
            Skip.IfNot(OperatingSystem.IsWindows());
            Assert.Equal(@"C:\OpenKh", OpenkhInstallation.ResolveDirectory(null, null, @"C:\OpenKh\Apps", true, null, @"C:\Users\u"), ignoreCase: true);
        }

        [Fact]
        public void SetDirectory_SameValueAfterRead_IsAllowed()
        {
            var current = OpenkhInstallation.Directory;
            OpenkhInstallation.SetDirectory(current);
            Assert.Equal(current, OpenkhInstallation.Directory);
        }

        [Fact]
        public void SetDirectory_DifferentValueAfterRead_Throws()
        {
            _ = OpenkhInstallation.Directory;
            var other = Path.Combine(Path.GetTempPath(), $"openkh-other-{Guid.NewGuid():N}");
            Assert.Throws<InvalidOperationException>(() => OpenkhInstallation.SetDirectory(other));
        }
    }
}
