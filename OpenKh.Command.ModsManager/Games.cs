using System;
using System.Linq;

namespace OpenKh.Command.ModsManager
{
    /// <summary>The --game names and the names the Mods Manager uses for folders, lists and launchGame.</summary>
    public static class Games
    {
        private static readonly (string Cli, string LaunchGame)[] All =
        {
            ("kh1", "kh1"), ("kh2", "kh2"), ("bbs", "bbs"), ("recom", "Recom"), ("kh3d", "kh3d"),
        };

        public static string Names => string.Join(", ", All.Select(g => g.Cli));

        public static bool TryToLaunchGame(string cliName, out string launchGame)
        {
            launchGame = All.FirstOrDefault(g => g.Cli.Equals(cliName?.Trim(), StringComparison.OrdinalIgnoreCase)).LaunchGame;
            return launchGame != null;
        }
    }
}
