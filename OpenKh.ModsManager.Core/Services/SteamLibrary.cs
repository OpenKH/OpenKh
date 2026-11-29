using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>
    /// Steam's libraries (where the PC collections are installed) and a game's launch options (under Proton,
    /// Panacea's proxy DLL loads only with a WINEDLLOVERRIDES launch option).
    /// </summary>
    public static class SteamLibrary
    {
        public const string Kh1525Folder = "KINGDOM HEARTS -HD 1.5+2.5 ReMIX-";
        public const string Kh28Folder = "KINGDOM HEARTS HD 2.8 Final Chapter Prologue";
        public const string Kh1525AppId = "2552430";
        public const string Kh28AppId = "2552440";

        /// <summary>The Steam folders of this machine that exist.</summary>
        public static IEnumerable<string> SteamRoots()
        {
            var candidates = new List<string>();
            if (OperatingSystem.IsWindows())
            {
                candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            }
            else
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                candidates.Add(Path.Combine(home, ".local", "share", "Steam"));
                candidates.Add(Path.Combine(home, ".steam", "steam"));
                candidates.Add(Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"));
            }
            var seen = new HashSet<string>();
            foreach (var candidate in candidates.Where(Directory.Exists))
            {
                var real = new DirectoryInfo(candidate).ResolveLinkTarget(true)?.FullName ?? Path.GetFullPath(candidate);
                if (seen.Add(real.TrimEnd(Path.DirectorySeparatorChar)))
                    yield return candidate;
            }
        }

        /// <summary>
        /// The 1.5+2.5 and 2.8 folders found in the libraries listed by the roots' libraryfolders.vdf (null when
        /// not found). A folder counts only with steam_api64.dll in it. Throws FileNotFoundException when no root
        /// has a libraryfolders.vdf.
        /// </summary>
        public static (string Kh1525, string Kh28) FindGames(IEnumerable<string> roots)
        {
            string kh1525 = null, kh28 = null;
            var anyLibraryFile = false;
            foreach (var root in roots)
            {
                var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf))
                    continue;
                anyLibraryFile = true;
                foreach (Match match in Regex.Matches(File.ReadAllText(vdf), @"""path""\s*""([^""]*)""", RegexOptions.IgnoreCase))
                {
                    var common = Path.Combine(match.Groups[1].Value.Replace(@"\\", @"\"), "steamapps", "common");
                    if (!Directory.Exists(common))
                        continue;
                    var remix = Path.Combine(common, Kh1525Folder);
                    var fcp = Path.Combine(common, Kh28Folder);
                    if (File.Exists(Path.Combine(remix, "steam_api64.dll")))
                        kh1525 = remix;
                    if (File.Exists(Path.Combine(fcp, "steam_api64.dll")))
                        kh28 = fcp;
                }
            }
            if (!anyLibraryFile)
                throw new FileNotFoundException("Steam's libraryfolders.vdf was not found.");
            return (kh1525, kh28);
        }

        /// <summary>The Windows app's messages after a detection: (text, title).</summary>
        public static (string Text, string Title) DetectionReport(string kh1525, string kh28)
        {
            const string missingFiles = "This may be caused by missing files in the game install folder. If you have an installation verify your game files through Steam to get the missing files and try again.";
            if (kh1525 == null && kh28 == null)
                return ($"No Game Install Locations Found\n{missingFiles}\nPlease Manually Browse To Your Game Install Directory", "Failure");
            if (kh1525 == null)
                return ($"Kingdom Hearts HD 1.5+2.5: MISSING ({missingFiles})\nKingdom Hearts HD 2.8: FOUND", "Success");
            if (kh28 == null)
                return ($"Kingdom Hearts HD 1.5+2.5: FOUND\nKingdom Hearts HD 2.8: MISSING({missingFiles})", "Success");
            return ("Kingdom Hearts HD 1.5+2.5: FOUND\nKingdom Hearts HD 2.8: FOUND", "Success");
        }

        /// <summary>The game's launch options from the first user's localconfig.vdf that has the app; null if none.</summary>
        public static string LaunchOptions(IEnumerable<string> roots, string appId)
        {
            foreach (var root in roots)
            {
                var userdata = Path.Combine(root, "userdata");
                if (!Directory.Exists(userdata))
                    continue;
                foreach (var config in Directory.EnumerateDirectories(userdata)
                    .Select(user => Path.Combine(user, "config", "localconfig.vdf")).Where(File.Exists))
                {
                    var block = AppBlock(File.ReadAllText(config), appId);
                    if (block == null)
                        continue;
                    var match = Regex.Match(block, @"^\s*""LaunchOptions""\s*""((?:[^""\\]|\\.)*)""", RegexOptions.Multiline);
                    return match.Success ? Regex.Unescape(match.Groups[1].Value) : null;
                }
            }
            return null;
        }

        /// <summary>True when the options make Wine load the proxy DLL from the game folder first (n or n,b).</summary>
        public static bool LoadsProxy(string launchOptions, string proxyName)
        {
            if (string.IsNullOrEmpty(launchOptions))
                return false;
            var dll = Path.GetFileNameWithoutExtension(proxyName);
            var overrides = Regex.Match(launchOptions, @"WINEDLLOVERRIDES=""?([^""\s]*)""?");
            if (!overrides.Success)
                return false;
            return overrides.Groups[1].Value.Split(';').Any(entry =>
            {
                var parts = entry.Split('=', 2);
                return parts.Length == 2
                    && parts[0].Split(',').Any(name => name.Trim().Equals(dll, StringComparison.OrdinalIgnoreCase))
                    && parts[1].Trim().StartsWith("n", StringComparison.OrdinalIgnoreCase);
            });
        }

        public static string NeededLaunchOption(string proxyName) =>
            $"WINEDLLOVERRIDES=\"{Path.GetFileNameWithoutExtension(proxyName).ToLowerInvariant()}=n,b\" %command%";

        // The { ... } block that follows "<appId>" inside the "apps" block.
        private static string AppBlock(string vdf, string appId)
        {
            var apps = vdf.IndexOf("\"apps\"", StringComparison.OrdinalIgnoreCase);
            if (apps < 0)
                return null;
            var key = Regex.Match(vdf.Substring(apps), $@"""{appId}""\s*\{{");
            if (!key.Success)
                return null;
            var start = apps + key.Index + key.Length;
            var depth = 1;
            for (var i = start; i < vdf.Length; i++)
            {
                if (vdf[i] == '"')
                {
                    for (i++; i < vdf.Length && vdf[i] != '"'; i++)
                        if (vdf[i] == '\\') i++;
                    continue;
                }
                if (vdf[i] == '{') depth++;
                else if (vdf[i] == '}' && --depth == 0)
                    return vdf.Substring(start, i - start);
            }
            return null;
        }
    }
}
