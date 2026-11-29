using McMaster.Extensions.CommandLineUtils;
using OpenKh.Tools.ModsManager;
using OpenKh.Tools.ModsManager.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OpenKh.Command.ModsManager
{
    [Command("openkh-mods", Description = "OpenKH Mods Manager on the command line.")]
    [Subcommand(typeof(ImportCommand), typeof(ListCommand), typeof(EnableCommand), typeof(DisableCommand),
        typeof(OrderCommand), typeof(InstallCommand), typeof(UpdateCommand), typeof(BuildCommand), typeof(LaunchCommand))]
    public class Program
    {
        internal static readonly ConsoleUserPrompt Prompt = new();

        [Option("--openkh-dir", Description = "The OpenKH install folder (default: $OPENKH_DIR, else ~/.local/share/openkh on Linux).")]
        public string OpenkhDir { get; set; }

        public static int Main(string[] args)
        {
            try
            {
                return CommandLineApplication.Execute<Program>(args);
            }
            catch (CommandParsingException e)
            {
                Console.Error.WriteLine($"error: {e.Message}");
                return 1;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"error: {e.Message}");
                return 1;
            }
        }

        private int OnExecute(CommandLineApplication app)
        {
            app.ShowHelp();
            return 0;
        }

        /// <summary>Binds the install folder; must run before anything reads ConfigurationService.</summary>
        internal void Start()
        {
            OpenkhInstallation.SetDirectory(OpenkhInstallation.ResolveDirectory(
                OpenkhDir,
                Environment.GetEnvironmentVariable("OPENKH_DIR"),
                AppContext.BaseDirectory,
                OperatingSystem.IsWindows(),
                Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
            Directory.CreateDirectory(OpenkhInstallation.Directory);
            UserPrompt.Current = Prompt;
        }

        internal static int Fail(string message)
        {
            Console.Error.WriteLine($"error: {message}");
            return 1;
        }

        internal static int Done(int exit = 0) => Prompt.Errors > 0 ? 1 : exit;
    }

    /// <summary>A subcommand that works on one game, selected like the Windows app's game tab.</summary>
    public abstract class GameCommand
    {
        public Program Parent { get; set; }

        [Option("--game", Description = "kh1, kh2, bbs, recom or kh3d (default: the last one used).")]
        public string Game { get; set; }

        protected int OnExecute()
        {
            Parent.Start();
            if (Game != null)
            {
                if (!Games.TryToLaunchGame(Game, out var launchGame))
                    return Program.Fail($"unknown game '{Game}'; use one of: {Games.Names}");
                if (ConfigurationService.LaunchGame != launchGame)
                    ConfigurationService.LaunchGame = launchGame;
            }
            return Run();
        }

        protected abstract int Run();

        protected static IReadOnlyList<string> InstalledMods() =>
            Directory.Exists(ConfigurationService.InstalledModsPath) ? ModsService.UnorderedMods.ToList() : new List<string>();

        protected static bool CheckModNames(IEnumerable<string> names, out string error)
        {
            var installed = InstalledMods();
            foreach (var name in names)
            {
                if (installed.Contains(name))
                    continue;
                var close = installed.Where(m => m.Contains(name, StringComparison.OrdinalIgnoreCase)
                        || name.Contains(m, StringComparison.OrdinalIgnoreCase)
                        || Distance(m.ToLowerInvariant(), name.ToLowerInvariant()) <= 2)
                    .ToList();
                error = close.Count > 0
                    ? $"no mod named '{name}' for {ConfigurationService.LaunchGame}; did you mean: {string.Join(", ", close)}?"
                    : $"no mod named '{name}' for {ConfigurationService.LaunchGame}; see 'openkh-mods list'.";
                return false;
            }
            error = null;
            return true;
        }

        private static int Distance(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (var j = 0; j <= b.Length; j++) d[0, j] = j;
            for (var i = 1; i <= a.Length; i++)
                for (var j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }
    }

    [Command("import", Description = "Imports an existing install once (settings and mod lists; mods stay where they are).")]
    public class ImportCommand
    {
        public Program Parent { get; set; }

        [Option("--from", Description = "The existing install folder, e.g. ~/OpenKH/openkh.")]
        public string From { get; set; }

        private int OnExecute()
        {
            if (string.IsNullOrEmpty(From))
                return Program.Fail("--from <folder> is required");
            Parent.Start();
            var result = InstallImport.Run(From, OpenkhInstallation.Directory);
            foreach (var file in result.Copied)
                Console.WriteLine($"wrote {file}");
            foreach (var problem in result.Problems)
                Console.Error.WriteLine($"problem: {problem}");
            return result.Problems.Count > 0 ? 1 : 0;
        }
    }

    [Command("list", Description = "Lists the mods: enabled first, in Build order.")]
    public class ListCommand : GameCommand
    {
        protected override int Run()
        {
            var installed = InstalledMods();
            if (installed.Count == 0)
            {
                Console.WriteLine($"no mods for {ConfigurationService.LaunchGame}");
                return 0;
            }
            var enabled = ModsService.EnabledMods.ToList();
            foreach (var mod in enabled)
                Console.WriteLine($"[x] {mod}");
            foreach (var mod in installed.Where(m => !enabled.Contains(m)))
                Console.WriteLine($"[ ] {mod}");
            return 0;
        }
    }

    [Command("enable", Description = "Enables mods (added at the end of the Build order).")]
    public class EnableCommand : GameCommand
    {
        [Argument(0, Description = "Mod names as 'list' shows them.")]
        public string[] Mods { get; set; } = Array.Empty<string>();

        protected override int Run()
        {
            if (!CheckModNames(Mods, out var error))
                return Program.Fail(error);
            var enabled = ConfigurationService.EnabledMods.ToList();
            enabled.AddRange(Mods.Where(m => !enabled.Contains(m)).Distinct());
            ConfigurationService.EnabledMods = enabled;
            return 0;
        }
    }

    [Command("disable", Description = "Disables mods.")]
    public class DisableCommand : GameCommand
    {
        [Argument(0, Description = "Mod names as 'list' shows them.")]
        public string[] Mods { get; set; } = Array.Empty<string>();

        protected override int Run()
        {
            if (!CheckModNames(Mods, out var error))
                return Program.Fail(error);
            ConfigurationService.EnabledMods = ConfigurationService.EnabledMods.Where(m => !Mods.Contains(m)).ToList();
            return 0;
        }
    }

    [Command("order", Description = "Moves an enabled mod to a position in the Build order (1 = first).")]
    public class OrderCommand : GameCommand
    {
        [Argument(0, Description = "Mod name.")]
        public string Mod { get; set; }

        [Argument(1, Description = "New position, 1-based.")]
        public int Position { get; set; }

        protected override int Run()
        {
            var enabled = ConfigurationService.EnabledMods.ToList();
            if (!enabled.Contains(Mod))
                return Program.Fail($"'{Mod}' is not enabled for {ConfigurationService.LaunchGame}");
            if (Position < 1 || Position > enabled.Count)
                return Program.Fail($"position must be 1 to {enabled.Count}");
            enabled.Remove(Mod);
            enabled.Insert(Position - 1, Mod);
            ConfigurationService.EnabledMods = enabled;
            return 0;
        }
    }

    [Command("install", Description = "Installs a mod from GitHub (owner/repo), a .zip or a .lua file.")]
    public class InstallCommand : GameCommand
    {
        [Argument(0, Description = "owner/repo, or a .zip / .lua file.")]
        public string Source { get; set; }

        [Option("--yes", Description = "Answer yes to questions (e.g. overwriting an installed mod).")]
        public bool Yes { get; set; }

        protected override int Run()
        {
            if (string.IsNullOrEmpty(Source))
                return Program.Fail("a source is required");
            Program.Prompt.AssumeYes = Yes;
            var isZip = Source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || Source.Contains("pcpatch", StringComparison.OrdinalIgnoreCase);
            var isLua = Source.EndsWith(".lua", StringComparison.OrdinalIgnoreCase);
            var name = isZip || isLua ? Path.GetFullPath(Source) : Source;
            try
            {
                ModsService.InstallMod(name, isZip, isLua, line => Console.WriteLine(line)).GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                return Program.Fail(e.Message);
            }
            return Program.Done();
        }
    }

    [Command("update", Description = "Updates installed mods from their Git remote.")]
    public class UpdateCommand : GameCommand
    {
        [Argument(0, Description = "Mod names; all mods with updates when empty.")]
        public string[] Mods { get; set; } = Array.Empty<string>();

        protected override int Run()
        {
            var names = Mods.ToList();
            if (names.Count == 0)
            {
                var updates = ModsService.FetchUpdates().ToBlockingEnumerable().ToList();
                names = updates.Where(u => u.UpdateCount > 0).Select(u => u.Name).ToList();
                if (names.Count == 0)
                {
                    Console.WriteLine("everything is up to date");
                    return 0;
                }
            }
            foreach (var name in names)
            {
                Console.WriteLine($"updating {name}");
                ModsService.Update(name, line => Console.WriteLine(line)).GetAwaiter().GetResult();
            }
            return Program.Done();
        }
    }

    [Command("build", Description = "Builds the enabled mods into the mod folder Panacea loads.")]
    public class BuildCommand : GameCommand
    {
        [Option("--fast", Description = "Fast mode (the Windows app's Build fast).")]
        public bool Fast { get; set; }

        protected override int Run()
        {
            var count = ModsService.EnabledMods.Count();
            if (count == 0)
                return Program.Fail($"no enabled mods for {ConfigurationService.LaunchGame}; see 'openkh-mods list' (and 'openkh-mods import' on a new install)");
            var ok = ModsService.RunPatcherAsync(Fast).GetAwaiter().GetResult();
            if (!ok)
                return Program.Done(1);
            Console.WriteLine($"built {count} mod{(count == 1 ? "" : "s")} into {ConfigurationService.CompiledModPath}");
            return Program.Done();
        }
    }

    [Command("launch", Description = "Starts the game through Steam with Panacea set to load the built mods.")]
    public class LaunchCommand : GameCommand
    {
        [Option("--dry-run", Description = "Write panacea_settings.txt and print the URL, without starting the game.")]
        public bool DryRun { get; set; }

        protected override int Run()
        {
            var kh3d = ConfigurationService.LaunchGame == "kh3d";
            var gameFolder = kh3d ? ConfigurationService.PcReleaseLocationKH3D : ConfigurationService.PcReleaseLocation;
            if (string.IsNullOrEmpty(gameFolder) || !Directory.Exists(gameFolder))
                return Program.Fail("the game folder is not set or does not exist; run 'openkh-mods import' or set it in the Mods Manager");
            if (ConfigurationService.PCVersion != "Steam")
                return Program.Fail($"only the Steam version can be launched from here (this install is set to {ConfigurationService.PCVersion})");

            if (ConfigurationService.PanaceaInstalled)
            {
                PanaceaSettings.PrepareLaunch(gameFolder,
                    PanaceaSettings.ModPathFor(ConfigurationService.CompiledModPath), ConfigurationService.LaunchGame);
            }
            var url = kh3d ? "steam://rungameid/2552440" : "steam://rungameid/2552430";
            Console.WriteLine(url);
            if (DryRun)
                return 0;
            var start = OperatingSystem.IsWindows()
                ? new ProcessStartInfo(url) { UseShellExecute = true }
                : new ProcessStartInfo("xdg-open", url);
            Process.Start(start);
            return 0;
        }
    }
}
