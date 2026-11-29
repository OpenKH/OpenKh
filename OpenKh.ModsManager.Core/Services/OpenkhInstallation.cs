using System;
using System.IO;

namespace OpenKh.Tools.ModsManager.Services
{
    public static class OpenkhInstallation
    {
        private const string ModManagerExecutableName = "OpenKh.Tools.ModsManager.exe";

        private static readonly object _lock = new();
        private static string _directory;

        /// <summary>
        /// The OpenKH install root: the one given to <see cref="SetDirectory"/>, else the folder-name rules of
        /// <see cref="GetDirectory"/> applied to the running program's folder.
        /// </summary>
        public static string Directory
        {
            get
            {
                lock (_lock)
                    return _directory ??= GetDirectory(AppContext.BaseDirectory);
            }
        }

        /// <summary>
        /// Sets the install root for a front end that does not live inside it (the command line, the Linux app).
        /// Call it before anything reads <see cref="Directory"/>; changing it afterwards would leave the
        /// configuration bound to the old folder, so that throws.
        /// </summary>
        public static void SetDirectory(string path)
        {
            var fullPath = Path.GetFullPath(path);
            lock (_lock)
            {
                if (_directory != null && _directory != fullPath)
                    throw new InvalidOperationException($"The OpenKH install directory was already used as '{_directory}'.");
                _directory = fullPath;
            }
        }

        /// <summary>
        /// The install root for a front end: <paramref name="cliDir"/>, then <paramref name="envDir"/>
        /// (OPENKH_DIR); else on Windows the folder-name rules of <see cref="GetDirectory"/>, elsewhere
        /// $XDG_DATA_HOME/openkh or ~/.local/share/openkh.
        /// </summary>
        public static string ResolveDirectory(string cliDir, string envDir, string appBaseDir, bool isWindows, string xdgDataHome, string home)
        {
            if (!string.IsNullOrEmpty(cliDir))
                return Path.GetFullPath(cliDir);
            if (!string.IsNullOrEmpty(envDir))
                return Path.GetFullPath(envDir);
            if (isWindows)
                return GetDirectory(appBaseDir);
            return !string.IsNullOrEmpty(xdgDataHome)
                ? Path.Combine(xdgDataHome, "openkh")
                : Path.Combine(home, ".local", "share", "openkh");
        }

        public static string GetDirectory(string applicationBaseDirectory)
        {
            var applicationDirectory = new DirectoryInfo(
                Path.GetFullPath(applicationBaseDirectory).TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                )
            );
            if (applicationDirectory.Name.Equals("Apps", StringComparison.OrdinalIgnoreCase)
                && applicationDirectory.Parent != null)
            {
                return applicationDirectory.Parent.FullName;
            }

            var appsDirectory = applicationDirectory.Parent;
            var installationDirectory = appsDirectory?.Parent;
            return applicationDirectory.Name.Equals("ModManager", StringComparison.OrdinalIgnoreCase)
                    && appsDirectory?.Name.Equals("Apps", StringComparison.OrdinalIgnoreCase) == true
                    && installationDirectory != null
                ? installationDirectory.FullName
                : applicationDirectory.FullName;
        }

        public static string GetModManagerExecutable(string installationDirectory)
        {
            var packagedPath = Path.Combine(installationDirectory, "Apps", ModManagerExecutableName);
            if (File.Exists(packagedPath))
                return packagedPath;

            var previousPackagedPath = Path.Combine(
                installationDirectory,
                "Apps",
                "ModManager",
                ModManagerExecutableName
            );

            return File.Exists(previousPackagedPath)
                ? previousPackagedPath
                : Path.Combine(installationDirectory, ModManagerExecutableName);
        }
    }
}
