using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>
    /// Writes the game folder's panacea_settings.txt (key=value lines read by Panacea). Keys given are set
    /// once, in place; every other line (unknown keys such as dev_path, comments, blank lines) is kept.
    /// </summary>
    public static class PanaceaSettings
    {
        public const string FileName = "panacea_settings.txt";

        /// <summary>Panacea's mod_path for a compiled mod folder: the folder above it, as Panacea sees it.</summary>
        public static string ModPathFor(string compiledModPath) =>
            PlatformPaths.ToPanaceaPath(Path.GetFullPath(Path.Combine(compiledModPath, "..")));

        /// <summary>
        /// Before a launch: creates the file with mod_path and show_console=False when it is missing (as the
        /// first launch always did), then sets quick_launch to the game.
        /// </summary>
        public static void PrepareLaunch(string gameFolder, string modPath, string launchGame)
        {
            if (!File.Exists(Path.Combine(gameFolder, FileName)))
                Update(gameFolder, new[] { ("mod_path", modPath), ("show_console", $"{false}") });
            Update(gameFolder, new[] { ("quick_launch", launchGame) });
        }

        public static void Update(string gameFolder, IReadOnlyList<(string Key, string Value)> values)
        {
            var path = Path.Combine(gameFolder, FileName);
            var lines = File.Exists(path)
                ? File.ReadAllText(path).Replace("\r\n", "\n").Split('\n').ToList()
                : new List<string>();
            if (lines.Count > 0 && lines[^1].Length == 0)
                lines.RemoveAt(lines.Count - 1);

            foreach (var (key, value) in values)
            {
                var first = lines.FindIndex(line => KeyOf(line) == key);
                if (first < 0)
                {
                    lines.Add($"{key}={value}");
                    continue;
                }
                lines[first] = $"{key}={value}";
                for (var i = lines.Count - 1; i > first; i--)
                {
                    if (KeyOf(lines[i]) == key)
                        lines.RemoveAt(i);
                }
            }

            File.WriteAllText(path, string.Concat(lines.Select(line => line + "\r\n")));
        }

        private static string KeyOf(string line)
        {
            var equals = line.IndexOf('=');
            return equals > 0 ? line.Substring(0, equals).Trim() : null;
        }
    }
}
