using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace OpenKh.Tools.ModsManager.Services
{
    public class PanaceaDependencyMissingException : Exception
    {
        public PanaceaDependencyMissingException(string dependency, Exception inner) :
            base($"Missing panacea dependency '{dependency}'.", inner)
        {
            Dependency = dependency;
        }

        public string Dependency { get; }
    }

    /// <summary>
    /// Installs OpenKH Panacea into a game folder: OpenKH.Panacea.dll under a proxy DLL name the game loads
    /// (DBGHELP.dll on Windows, version.dll under Wine / Proton, which needs WINEDLLOVERRIDES), and its
    /// audio dependencies in &lt;game&gt;/dependencies.
    /// </summary>
    public static class PanaceaInstaller
    {
        public const string DllName = "OpenKH.Panacea.dll";
        private const string WindowsProxy = "DBGHELP.dll";
        private const string WineProxy = "version.dll";

        public static readonly string[] Dependencies =
        {
            "avcodec-vgmstream-59.dll", "avformat-vgmstream-59.dll", "avutil-vgmstream-57.dll", "bass.dll",
            "bass_vgmstream.dll", "libatrac9.dll", "libcelt-0061.dll", "libcelt-0110.dll", "libg719_decode.dll",
            "libmpg123-0.dll", "libspeex-1.dll", "libvorbis.dll", "swresample-vgmstream-4.dll",
        };

        public static string ProxyName(bool windows) => windows ? WindowsProxy : WineProxy;

        /// <summary>
        /// True when the game folder holds the bundled Panacea under either proxy name. A missing bundled DLL
        /// (a development build) counts as installed, as it always did.
        /// </summary>
        public static bool IsInstalled(string gameFolder, string bundledDll)
        {
            if (!File.Exists(bundledDll))
                return true;
            var expected = Md5(bundledDll);
            return new[] { WindowsProxy, WineProxy }
                .Select(name => Path.Combine(gameFolder, name))
                .Any(path => File.Exists(path) && Md5(path).SequenceEqual(expected));
        }

        /// <summary>Copies Panacea under the proxy name and removes the other name.</summary>
        public static void CopyProxy(string gameFolder, string sourceDir, bool windows)
        {
            File.Copy(Path.Combine(sourceDir, DllName), Path.Combine(gameFolder, ProxyName(windows)), true);
            File.Delete(Path.Combine(gameFolder, ProxyName(!windows)));
        }

        /// <summary>
        /// Copies Panacea and its dependencies. A missing dependency rolls the install back and throws
        /// <see cref="PanaceaDependencyMissingException"/>.
        /// </summary>
        public static void Install(string gameFolder, string sourceDir, bool windows)
        {
            var dependenciesFolder = Path.Combine(gameFolder, "dependencies");
            Directory.CreateDirectory(dependenciesFolder);
            CopyProxy(gameFolder, sourceDir, windows);
            foreach (var dependency in Dependencies)
            {
                try
                {
                    File.Copy(Path.Combine(sourceDir, dependency), Path.Combine(dependenciesFolder, dependency), true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    DeleteFiles(gameFolder);
                    throw new PanaceaDependencyMissingException(dependency, ex);
                }
            }
        }

        /// <summary>The first panacea_settings.txt content (mod_path, show_console=False) in each existing folder.</summary>
        public static void WriteInitialSettings(IEnumerable<string> gameFolders, string modPath)
        {
            foreach (var folder in gameFolders.Where(f => !string.IsNullOrEmpty(f) && Directory.Exists(f)))
                PanaceaSettings.Update(folder, new[] { ("mod_path", modPath), ("show_console", $"{false}") });
        }

        /// <summary>Removes Panacea, its dependencies and the folder's panacea_settings.txt, if Panacea is there.</summary>
        public static void Remove(string gameFolder)
        {
            if (!File.Exists(Path.Combine(gameFolder, WindowsProxy)) && !File.Exists(Path.Combine(gameFolder, WineProxy)))
                return;
            DeleteFiles(gameFolder);
            File.Delete(Path.Combine(gameFolder, PanaceaSettings.FileName));
        }

        private static void DeleteFiles(string gameFolder)
        {
            File.Delete(Path.Combine(gameFolder, WindowsProxy));
            File.Delete(Path.Combine(gameFolder, WineProxy));
            foreach (var dependency in Dependencies)
                File.Delete(Path.Combine(gameFolder, "dependencies", dependency));
        }

        private static byte[] Md5(string path)
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(path);
            return md5.ComputeHash(stream);
        }
    }
}
