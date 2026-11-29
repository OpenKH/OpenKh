using OpenKh.Tools.ModsManager.Services;
using System.IO.Compression;
using Xunit;

namespace OpenKh.Tests.ModsManager
{
    /// <summary>
    /// The WPF wizard waits for the download on its UI thread (sync over async). Core must not need that
    /// thread to finish: its awaits use ConfigureAwait(false).
    /// </summary>
    public class LuaBackendDownloadTest : IDisposable
    {
        private readonly string _temp = Path.Combine(Path.GetTempPath(), $"openkh-luadl-{Guid.NewGuid():N}");

        public LuaBackendDownloadTest() => Directory.CreateDirectory(_temp);

        public void Dispose()
        {
            Directory.Delete(_temp, true);
            GC.SuppressFinalize(this);
        }

        // A UI thread that is blocked: posted continuations never run.
        private sealed class BlockedContext : SynchronizationContext
        {
            public override void Post(SendOrPostCallback d, object state) { }
        }

        private static MemoryStream Zip()
        {
            var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            using (var writer = new StreamWriter(archive.CreateEntry("LuaBackend.toml").Open()))
                writer.Write("[kh1]");
            stream.Position = 0;
            return stream;
        }

        [Fact]
        public void Download_DoesNotNeedTheCallersContext()
        {
            var previous = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new BlockedContext());
            try
            {
                var task = LuaBackendInstaller.DownloadAsync(_temp,
                    () => Task.Run(() => ("LuaBackend.zip", "https://example/LuaBackend.zip")),
                    url => Task.Run<Stream>(async () => { await Task.Delay(20); return Zip(); }));
                Assert.True(task.Wait(TimeSpan.FromSeconds(10)), "the download waited for a blocked UI thread");
                Assert.True(File.Exists(Path.Combine(task.Result, "LuaBackend.toml")));
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }
    }
}
