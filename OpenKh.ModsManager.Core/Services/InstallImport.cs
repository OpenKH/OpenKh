using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace OpenKh.Tools.ModsManager.Services
{
    public record ImportResult(IReadOnlyList<string> Copied, IReadOnlyList<string> Problems);

    /// <summary>
    /// One-time import of an install made by the Windows Mods Manager (for example under Wine) into a native
    /// one: the settings and the enabled-mod lists are copied, Z: paths become native paths, and the new install
    /// points at the old mods and mod folders instead of copying them. The old install is not changed.
    /// </summary>
    public static class InstallImport
    {
        private const string ConfigName = "mods-manager.yml";

        private static readonly string[] PathKeys =
        {
            "pcReleaseLocation", "pcReleaseLocationKH3D", "extractedGameDataPath",
            "installedModsPath", "installedCollectionsPath", "compiledModPath",
        };

        public static ImportResult Run(string fromRoot, string toRoot)
        {
            var copied = new List<string>();
            var problems = new List<string>();
            var toConfig = Path.Combine(toRoot, ConfigName);
            var fromConfig = Path.Combine(fromRoot, ConfigName);

            // A config with no folder set is only the game choice a command saved before the import; it is
            // replaced. One with folders set was imported or set up already.
            if (File.Exists(toConfig) && HasPathsSet(toConfig))
                return new ImportResult(copied, new[] { $"{toRoot} is already set up ({ConfigName} has folders set); nothing was changed." });
            if (!File.Exists(fromConfig))
                return new ImportResult(copied, new[] { $"{fromConfig} was not found." });

            var lists = Directory.EnumerateFiles(fromRoot, "mods-*.txt")
                .Concat(Directory.EnumerateFiles(fromRoot, "collection-mods-*.json"))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();
            var existing = lists.Select(f => Path.Combine(toRoot, Path.GetFileName(f))).Where(File.Exists).ToList();
            if (existing.Count > 0)
                return new ImportResult(copied, new[] { $"{string.Join(", ", existing.Select(Path.GetFileName))} already exist in {toRoot} (mods were enabled there before the import); move them away and import again. Nothing was changed." });

            var stream = new YamlStream();
            using (var reader = new StreamReader(fromConfig))
                stream.Load(reader);
            var root = (YamlMappingNode)stream.Documents[0].RootNode;

            foreach (var key in PathKeys)
            {
                var value = Get(root, key);
                if (PlatformPaths.TryFromWindowsPath(value, out var native))
                {
                    Set(root, key, native ?? "");
                }
                else
                {
                    problems.Add($"{key}: '{value}' is not on drive Z: and has no fixed place here; set it again.");
                    Set(root, key, "");
                }
            }

            if (string.IsNullOrEmpty(Get(root, "installedModsPath")))
                Set(root, "installedModsPath", Path.Combine(Path.GetFullPath(fromRoot), "mods"));
            if (string.IsNullOrEmpty(Get(root, "installedCollectionsPath")))
                Set(root, "installedCollectionsPath", Path.Combine(Path.GetFullPath(fromRoot), "mods", "collections"));
            // The built mods stay in the old mod folder too: the game makes large files there (KH1-in-ReCom
            // writes about 1 GB at its first start), and Panacea's mod_path stays the same.
            if (string.IsNullOrEmpty(Get(root, "compiledModPath")))
                Set(root, "compiledModPath", Path.Combine(Path.GetFullPath(fromRoot), "mod"));

            Directory.CreateDirectory(toRoot);
            var yaml = new StringWriter();
            stream.Save(yaml, assignAnchors: false);
            File.WriteAllText(toConfig, EmptyAsAbsent(yaml.ToString()));
            copied.Add(toConfig);

            foreach (var file in lists)
            {
                var target = Path.Combine(toRoot, Path.GetFileName(file));
                File.Copy(file, target);
                copied.Add(target);
            }

            return new ImportResult(copied, problems);
        }

        private static bool HasPathsSet(string config)
        {
            var stream = new YamlStream();
            using (var reader = new StreamReader(config))
                stream.Load(reader);
            if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
                return false;
            return PathKeys.Any(key => !string.IsNullOrEmpty(Get(root, key)));
        }

        private static string Get(YamlMappingNode root, string key) =>
            root.Children.TryGetValue(new YamlScalarNode(key), out var node) ? (node as YamlScalarNode)?.Value : null;

        private static void Set(YamlMappingNode root, string key, string value) =>
            root.Children[new YamlScalarNode(key)] = new YamlScalarNode(value);

        // The emitter quotes every empty value (key: ''), which reads back as "" where the Windows app wrote
        // "key: " (null); ConfigurationService treats "" as a set, relative path (e.g. compiledModPath), so
        // empty values are written back the Windows app's way.
        private static string EmptyAsAbsent(string yaml) =>
            Regex.Replace(yaml, @"^([^\s:#][^:]*): ''$", "$1: ", RegexOptions.Multiline);
    }
}
