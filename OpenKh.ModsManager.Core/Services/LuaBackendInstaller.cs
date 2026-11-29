using Octokit;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace OpenKh.Tools.ModsManager.Services
{
    public class LuaBackendArchiveException : Exception
    {
        public LuaBackendArchiveException(string fileName, Exception inner) :
            base($"Unable to extract \"{fileName}\" as it is not a zip file. You may have to install it manually.", inner)
        { }
    }

    /// <summary>
    /// LuaBackend (github.com/Sirius902/LuaBackend) in a game folder, loaded by Panacea as LuaBackend.dll.
    /// The awaits do not return to the caller's context: the WPF wizard waits for them on its UI thread.
    /// </summary>
    public static class LuaBackendInstaller
    {
        public const string DllName = "LuaBackend.dll";
        public const string TomlName = "LuaBackend.toml";

        public static bool IsInstalled(string gameFolder) =>
            File.Exists(Path.Combine(gameFolder, DllName)) && File.Exists(Path.Combine(gameFolder, TomlName));

        /// <summary>Downloads the latest release and extracts it into tempDir/LuaBackend; returns that folder.</summary>
        public static Task<string> DownloadAsync(string tempDir) =>
            DownloadAsync(tempDir, LatestReleaseAsset, OpenUrl);

        /// <summary>The same with the release lookup and the download given (tests).</summary>
        public static async Task<string> DownloadAsync(string tempDir,
            Func<Task<(string Name, string Url)>> latestReleaseAsset, Func<string, Task<Stream>> openUrl)
        {
            var (name, url) = await latestReleaseAsset().ConfigureAwait(false);
            var archive = Path.Combine(tempDir, "LuaBackend" + Path.GetExtension(name));
            var extracted = Path.Combine(tempDir, "LuaBackend");

            using (var input = await openUrl(url).ConfigureAwait(false))
            using (var output = File.Create(archive))
                await input.CopyToAsync(output).ConfigureAwait(false);

            try
            {
                using var zip = ZipFile.OpenRead(archive);
                zip.ExtractToDirectory(extracted, true);
            }
            catch (InvalidDataException ex)
            {
                throw new LuaBackendArchiveException(Path.GetFileName(archive), ex);
            }
            finally
            {
                File.Delete(archive);
            }
            return extracted;
        }

        private static async Task<(string Name, string Url)> LatestReleaseAsset()
        {
            var github = new GitHubClient(new ProductHeaderValue("LuaBackend"));
            var release = await github.Repository.Release.GetLatest("Sirius902", "LuaBackend").ConfigureAwait(false);
            return (release.Assets[0].Name, release.Assets[0].BrowserDownloadUrl);
        }

        private static readonly HttpClient Http = new();

        private static Task<Stream> OpenUrl(string url) => Http.GetStreamAsync(url);

        /// <summary>Moves the release's DBGHELP.dll in as LuaBackend.dll and its LuaBackend.toml (with '/' paths).</summary>
        public static void Place(string extracted, string gameFolder)
        {
            var dll = Path.Combine(extracted, "DBGHELP.dll");
            if (File.Exists(dll))
                File.Move(dll, Path.Combine(gameFolder, DllName), true);
            var toml = Path.Combine(extracted, TomlName);
            if (File.Exists(toml))
            {
                var target = Path.Combine(gameFolder, TomlName);
                File.Move(toml, target, true);
                File.WriteAllText(target, LuaBackendToml.Normalize(File.ReadAllText(target)));
            }
        }

        public static void Remove(string gameFolder)
        {
            File.Delete(Path.Combine(gameFolder, DllName));
            File.Delete(Path.Combine(gameFolder, TomlName));
        }
    }
}
