using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>
    /// The edits the Mods Manager makes to LuaBackend.toml so LuaBackend also runs the Lua scripts of the
    /// built mods (&lt;mod folder&gt;/&lt;game&gt;/scripts).
    /// </summary>
    public static class LuaBackendToml
    {
        /// <summary>TOML section, the Mods Manager's game folder name, and the name shown to the user.</summary>
        public static readonly (string Section, string Folder, string Display)[] Games =
        {
            ("kh1", "kh1", "KH1"), ("kh2", "kh2", "KH2"), ("bbs", "bbs", "BBS"), ("recom", "Recom", "ReCoM"), ("kh3d", "kh3d", "KH3D"),
        };

        public static string Normalize(string toml) => toml.Replace("\\", "/");

        /// <summary>
        /// The scripts folder of a game's built mods as LuaBackend sees it inside the game
        /// (Z:/... on Linux, where the game runs in Proton).
        /// </summary>
        public static string ScriptPathFor(string compiledModPath, string folder) =>
            (PlatformPaths.ToPanaceaPath(Path.GetFullPath(Path.Combine(compiledModPath, ".."))) + "/" + folder + "/scripts")
                .Replace("\\", "/");

        /// <summary>Adds the path as the last entry of the section's scripts list.</summary>
        public static string AddScriptPath(string toml, string section, string scriptPath)
        {
            var (start, end) = ScriptsLine(toml, section);
            var close = toml.LastIndexOf(']', end - 1, end - start);
            return toml.Insert(close, $", {{path = \"{scriptPath}\" , relative = false}}");
        }

        /// <summary>Rewrites the section's scripts list as the game's own folder plus the path.</summary>
        public static string ReplaceScriptPaths(string toml, string section, string scriptPath)
        {
            var (start, end) = ScriptsLine(toml, section);
            return toml.Remove(start, end - start).Insert(start,
                $"scripts = [{{ path = \"scripts/{section}/\", relative = true }}, {{path = \"{scriptPath}\" , relative = false}}]");
        }

        /// <summary>True when the scripts of some Mods Manager's built mods are already set for the game.</summary>
        public static bool HasOpenkhPath(string toml, string folder) => toml.Contains($"mod/{folder}/scripts");

        public static string AlreadyConfiguredQuestion(string display) =>
            $"Your Lua Backend is already configured to run Lua scripts for {display} from an OpenKH Mod Manager." +
            $" Do you want to change Lua Backend to run scripts for {display} from this version of OpenKH Mod Manager instead?";

        /// <summary>
        /// The Mods Manager's edit for the ticked games (Folder names) of one collection: on install the mod
        /// scripts path is added; on reconfigure the scripts list is rewritten, after <paramref name="askReplace"/>
        /// (given the game's Display name) agrees when some Mods Manager's path is already there. Steam: the
        /// game_docs lines are switched.
        /// </summary>
        public static string Configure(string toml, IEnumerable<string> tickedFolders, bool collection28, bool reconfigure,
            string compiledModPath, Func<string, bool> askReplace, bool steam)
        {
            toml = Normalize(toml);
            foreach (var game in Games)
            {
                if (!tickedFolders.Contains(game.Folder) || (game.Section == "kh3d") != collection28)
                    continue;
                var scriptPath = ScriptPathFor(compiledModPath, game.Folder);
                if (!reconfigure)
                    toml = AddScriptPath(toml, game.Section, scriptPath);
                else if (!HasOpenkhPath(toml, game.Folder) || askReplace(game.Display))
                    toml = ReplaceScriptPaths(toml, game.Section, scriptPath);
            }
            return steam ? UseSteamDocs(toml) : toml;
        }

        /// <summary>Steam keeps the games' documents in "My Games/...": swaps which game_docs line is commented.</summary>
        public static string UseSteamDocs(string toml)
        {
            foreach (var (section, docs) in new[]
            {
                ("kh3d", "KINGDOM HEARTS HD 2.8 Final Chapter Prologue"), ("recom", "KINGDOM HEARTS HD 1.5+2.5 ReMIX"),
                ("bbs", "KINGDOM HEARTS HD 1.5+2.5 ReMIX"), ("kh2", "KINGDOM HEARTS HD 1.5+2.5 ReMIX"),
                ("kh1", "KINGDOM HEARTS HD 1.5+2.5 ReMIX"),
            })
            {
                var sectionStart = toml.IndexOf($"[{section}]", StringComparison.Ordinal);
                if (sectionStart < 0)
                    continue;
                var other = toml.IndexOf($"game_docs = \"{docs}\"", sectionStart, StringComparison.Ordinal);
                var steam = toml.IndexOf($"# game_docs = \"My Games/{docs}\"", sectionStart, StringComparison.Ordinal);
                if (other > 0 && steam > 0)
                {
                    toml = toml.Remove(steam, 2);
                    toml = toml.Insert(other, "# ");
                }
            }
            return toml;
        }

        private static (int Start, int End) ScriptsLine(string toml, string section)
        {
            var sectionStart = toml.IndexOf($"[{section}]", StringComparison.Ordinal);
            if (sectionStart < 0)
                throw new InvalidDataException($"LuaBackend.toml has no [{section}] section.");
            var start = toml.IndexOf("scripts", sectionStart, StringComparison.Ordinal);
            var end = toml.IndexOf('\n', start);
            if (end < 0)
                end = toml.Length;
            if (end > 0 && toml[end - 1] == '\r')
                end--;
            return (start, end);
        }
    }
}
